"""
RabbitMQ consumer for processing leadsheet file upload events.

Consumes FileUploadedIntegrationEvent from filestorage.events exchange,
processes PDFs to generate thumbnails and previews, and publishes results.
"""

import aio_pika
import json
import logging
from typing import Optional
from uuid import UUID
from datetime import datetime
import asyncio

from app.core.config import settings
from app.models.events import FileUploadedIntegrationEvent, SheetPreviewGeneratedEvent
from app.services.pdf_processor import PDFProcessor, PDFProcessingError
from app.services.storage_service import StorageService, StorageError
from app.messaging.publisher import EventPublisher, PublisherError


logger = logging.getLogger(__name__)


class LeadsheetConsumer:
    """Consumer for processing leadsheet file upload events."""
    
    def __init__(self):
        """Initialize consumer with services."""
        self.connection: Optional[aio_pika.Connection] = None
        self.channel: Optional[aio_pika.Channel] = None
        self.queue: Optional[aio_pika.Queue] = None
        
        self.pdf_processor = PDFProcessor()
        self.storage = StorageService()
        self.publisher = EventPublisher()
    
    async def start(self):
        """Start consuming messages from RabbitMQ."""
        try:
            logger.info("Starting leadsheet consumer...")
            
            # Connect publisher first
            await self.publisher.connect()
            
            # Connect to RabbitMQ
            logger.info(
                f"Connecting to RabbitMQ: {settings.rabbitmq_host}:{settings.rabbitmq_port}"
            )
            
            self.connection = await aio_pika.connect_robust(
                host=settings.rabbitmq_host,
                port=settings.rabbitmq_port,
                login=settings.rabbitmq_user,
                password=settings.rabbitmq_password,
                virtualhost=settings.rabbitmq_vhost
            )
            
            self.channel = await self.connection.channel()
            await self.channel.set_qos(prefetch_count=1)  # Process one message at a time
            
            # Declare exchange
            exchange = await self.channel.declare_exchange(
                settings.filestorage_exchange,
                aio_pika.ExchangeType.FANOUT,
                durable=True
            )
            
            # Declare queue
            self.queue = await self.channel.declare_queue(
                settings.queue_name,
                durable=True
            )
            
            # Bind queue to exchange
            await self.queue.bind(exchange)
            
            logger.info(
                f"Consumer connected: exchange={settings.filestorage_exchange}, "
                f"queue={settings.queue_name}"
            )
            
            # Start consuming
            await self.queue.consume(self._process_message)
            
            logger.info("Consumer started successfully")
            
        except Exception as e:
            logger.error(f"Failed to start consumer: {e}", exc_info=True)
            raise
    
    async def stop(self):
        """Stop consumer and close connections."""
        try:
            logger.info("Stopping consumer...")
            
            if self.channel:
                await self.channel.close()
            if self.connection:
                await self.connection.close()
            
            await self.publisher.disconnect()
            
            logger.info("Consumer stopped")
            
        except Exception as e:
            logger.warning(f"Error during consumer shutdown: {e}")
    
    async def _process_message(self, message: aio_pika.IncomingMessage):
        """
        Process incoming message from RabbitMQ.
        
        Args:
            message: Incoming message from queue
        """
        async with message.process():
            try:
                # Parse message body
                body = message.body.decode('utf-8')
                logger.debug(f"Received message: {body}")
                
                data = json.loads(body)
                event = FileUploadedIntegrationEvent(**data)
                
                # Filter: only process leadsheet main files
                if not self._should_process(event):
                    logger.info(
                        f"Skipping event: entityType={event.entity_type}, purpose={event.purpose}"
                    )
                    return
                
                logger.info(
                    f"Processing leadsheet file upload: leadsheetId={event.entity_id}, "
                    f"fileId={event.file_id}, objectKey={event.object_key}"
                )
                
                # Process the leadsheet
                await self._process_leadsheet(event)
                
            except json.JSONDecodeError as e:
                logger.error(f"Failed to parse message JSON: {e}")
            except Exception as e:
                logger.error(f"Error processing message: {e}", exc_info=True)
    
    def _should_process(self, event: FileUploadedIntegrationEvent) -> bool:
        """
        Check if event should be processed.
        
        Args:
            event: File upload event
            
        Returns:
            True if event should be processed
        """
        return (
            event.entity_type == "leadsheets" and
            event.purpose == "main" and
            event.content_type == "application/pdf"
        )
    
    async def _process_leadsheet(self, event: FileUploadedIntegrationEvent):
        """
        Process leadsheet PDF to generate thumbnail and previews.
        
        Args:
            event: File upload event
        """
        start_time = datetime.utcnow()
        leadsheet_id = event.entity_id
        
        try:
            # Download PDF from MinIO
            logger.info(f"Downloading PDF: {event.object_key}")
            pdf_bytes = await self.storage.download_file(event.object_key)
            
            # Get page count
            page_count = await self.pdf_processor.get_page_count(pdf_bytes)
            logger.info(f"PDF has {page_count} pages")
            
            # Generate thumbnail
            logger.info("Generating thumbnail...")
            thumbnail_bytes, thumbnail_content_type = await self.pdf_processor.generate_thumbnail(
                pdf_bytes
            )
            
            # Upload thumbnail to MinIO
            thumbnail_object_key = await self.storage.generate_object_key(
                leadsheet_id, "thumbnail", "jpg"
            )
            await self.storage.upload_file(
                thumbnail_bytes, thumbnail_object_key, thumbnail_content_type
            )
            thumbnail_url = await self.storage.get_public_url(thumbnail_object_key)
            
            logger.info(f"Thumbnail uploaded: {thumbnail_object_key}")
            
            # Generate preview pages
            logger.info("Generating preview pages...")
            preview_images, metadata = await self.pdf_processor.generate_preview_pages(pdf_bytes)
            
            # Upload preview pages
            preview_urls = {}
            for idx, preview_bytes in enumerate(preview_images):
                page_num = idx + 1
                preview_object_key = await self.storage.generate_object_key(
                    leadsheet_id, f"preview/page{page_num}", "png"
                )
                await self.storage.upload_file(
                    preview_bytes, preview_object_key, "image/png"
                )
                preview_url = await self.storage.get_public_url(preview_object_key)
                preview_urls[f"page{page_num}"] = preview_url
            
            logger.info(f"Uploaded {len(preview_images)} preview pages")
            
            # Calculate processing duration
            duration_ms = int((datetime.utcnow() - start_time).total_seconds() * 1000)
            
            # Publish success event
            result_event = SheetPreviewGeneratedEvent(
                leadsheet_id=leadsheet_id,
                thumbnail_file_id=UUID(thumbnail_object_key.split('/')[-1].split('.')[0]),
                thumbnail_object_key=thumbnail_object_key,
                thumbnail_url=thumbnail_url,
                preview_urls=preview_urls,
                processed_at=datetime.utcnow(),
                processing_duration_ms=duration_ms,
                success=True,
                page_count=page_count,
                processor_version=settings.processor_version
            )
            
            await self.publisher.publish_event(result_event)
            
            logger.info(
                f"Successfully processed leadsheet {leadsheet_id} in {duration_ms}ms"
            )
            
        except (PDFProcessingError, StorageError, PublisherError) as e:
            # Known errors - publish failure event
            logger.error(f"Processing failed for leadsheet {leadsheet_id}: {e}")
            await self._publish_failure_event(leadsheet_id, str(e), start_time)
            
        except Exception as e:
            # Unexpected errors
            logger.error(
                f"Unexpected error processing leadsheet {leadsheet_id}: {e}",
                exc_info=True
            )
            await self._publish_failure_event(
                leadsheet_id,
                f"Unexpected error: {e}",
                start_time
            )
    
    async def _publish_failure_event(
        self,
        leadsheet_id: UUID,
        error_message: str,
        start_time: datetime
    ):
        """
        Publish failure event when processing fails.
        
        Args:
            leadsheet_id: Leadsheet UUID
            error_message: Error description
            start_time: Processing start time
        """
        try:
            duration_ms = int((datetime.utcnow() - start_time).total_seconds() * 1000)
            
            failure_event = SheetPreviewGeneratedEvent(
                leadsheet_id=leadsheet_id,
                processed_at=datetime.utcnow(),
                processing_duration_ms=duration_ms,
                success=False,
                error_message=error_message,
                processor_version=settings.processor_version,
                preview_urls={}
            )
            
            await self.publisher.publish_event(failure_event)
            logger.info(f"Published failure event for leadsheet {leadsheet_id}")
            
        except Exception as e:
            logger.error(f"Failed to publish failure event: {e}")
