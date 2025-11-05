"""
Event consumer for processing incoming messages.
"""

import asyncio
import json
import logging
from typing import Callable, Dict, Any, Optional
from dataclasses import dataclass
from datetime import datetime
import aio_pika
from aio_pika import ExchangeType
from app.core.config import settings as get_settings

logger = logging.getLogger(__name__)


@dataclass
class FileUploadedEvent:
    """Event data for file uploaded notifications."""
    file_id: str
    object_key: str
    owner_id: str
    uploaded_at: datetime
    purpose: str
    entity_type: str
    entity_id: str
    content_type: str = ""
    file_size: int = 0
    
    @classmethod
    def from_dict(cls, data: Dict[str, Any]) -> 'FileUploadedEvent':
        """Create event from dictionary data."""
        return cls(
            file_id=data.get('fileId', ''),
            object_key=data.get('objectKey', ''),
            owner_id=data.get('ownerId', ''),
            uploaded_at=datetime.fromisoformat(data.get('uploadedAt', '').replace('Z', '+00:00')),
            purpose=data.get('purpose', ''),
            entity_type=data.get('entityType', ''),
            entity_id=data.get('entityId', ''),
            content_type=data.get('contentType', ''),
            file_size=data.get('fileSize', 0)
        )


class EventConsumer:
    """Consumer for processing file upload events."""
    
    def __init__(self):
        self.settings = get_settings()
        self._connection: Optional[aio_pika.Connection] = None
        self._channel: Optional[aio_pika.Channel] = None
        self._queue: Optional[aio_pika.Queue] = None
        self._event_handler: Optional[Callable] = None
    
    async def connect(self) -> None:
        """Connect to RabbitMQ."""
        try:
            connection_url = (
                f"amqp://{self.settings.rabbitmq_user}:{self.settings.rabbitmq_password}"
                f"@{self.settings.rabbitmq_host}:{self.settings.rabbitmq_port}/"
            )
            
            self._connection = await aio_pika.connect_robust(connection_url)
            self._channel = await self._connection.channel()
            
            # Declare exchange
            exchange = await self._channel.declare_exchange(
                self.settings.rabbitmq_exchange_in,
                ExchangeType.FANOUT,
                durable=True
            )
            
            # Declare queue
            self._queue = await self._channel.declare_queue(
                self.settings.rabbitmq_queue,
                durable=True
            )
            
            # Bind queue to exchange
            await self._queue.bind(exchange)
            
            logger.info(f"Connected to RabbitMQ: {self.settings.rabbitmq_host}:{self.settings.rabbitmq_port}")
            
        except Exception as e:
            logger.error(f"Failed to connect to RabbitMQ: {e}")
            raise
    
    async def disconnect(self) -> None:
        """Disconnect from RabbitMQ."""
        try:
            if self._connection and not self._connection.is_closed:
                await self._connection.close()
            logger.info("Disconnected from RabbitMQ")
        except Exception as e:
            logger.error(f"Error disconnecting from RabbitMQ: {e}")
    
    def set_event_handler(self, handler: Callable[[FileUploadedEvent], None]) -> None:
        """Set the handler function for processing events."""
        self._event_handler = handler
    
    async def start_consuming(self) -> None:
        """Start consuming messages from the queue."""
        if not self._queue:
            raise RuntimeError("Not connected to RabbitMQ")
        
        if not self._event_handler:
            raise RuntimeError("No event handler set")
        
        logger.info("Starting to consume events...")
        
        async def process_message(message: aio_pika.IncomingMessage) -> None:
            """Process incoming message."""
            async with message.process():
                try:
                    # Parse message
                    message_data = json.loads(message.body.decode())
                    event = FileUploadedEvent.from_dict(message_data)
                    
                    logger.info(f"Received file upload event: {event.file_id}")
                    
                    # Filter for PDF files only
                    if event.purpose in ['main', 'score'] and event.content_type == 'application/pdf':
                        await self._event_handler(event)
                    else:
                        logger.debug(f"Skipping non-PDF file: {event.content_type}, purpose: {event.purpose}")
                    
                except Exception as e:
                    logger.error(f"Error processing message: {e}", exc_info=True)
                    # Message will be rejected and not requeued due to exception
        
        # Start consuming
        await self._queue.consume(process_message)
        logger.info("Event consumer started")
    
    async def stop_consuming(self) -> None:
        """Stop consuming messages."""
        if self._queue:
            await self._queue.cancel()
        logger.info("Event consumer stopped")