"""
RabbitMQ event publisher for sending SheetPreviewGeneratedEvent messages.

Publishes to the sheetprocessing.events exchange with routing key "sheet.preview.generated".
"""

import aio_pika
import json
import logging
from typing import Optional
from datetime import datetime

from app.config import settings
from app.models.events import SheetPreviewGeneratedEvent


logger = logging.getLogger(__name__)


class PublisherError(Exception):
    """Raised when event publishing fails."""
    pass


class EventPublisher:
    """Service for publishing events to RabbitMQ."""
    
    def __init__(self):
        """Initialize publisher with configuration."""
        self.connection: Optional[aio_pika.Connection] = None
        self.channel: Optional[aio_pika.Channel] = None
        self.exchange: Optional[aio_pika.Exchange] = None
    
    async def connect(self):
        """Establish connection to RabbitMQ and declare exchange."""
        try:
            logger.info(
                f"Connecting to RabbitMQ: {settings.rabbitmq_host}:{settings.rabbitmq_port}"
            )
            
            # Create connection
            self.connection = await aio_pika.connect_robust(
                host=settings.rabbitmq_host,
                port=settings.rabbitmq_port,
                login=settings.rabbitmq_user,
                password=settings.rabbitmq_password,
                virtualhost=settings.rabbitmq_vhost
            )
            
            # Create channel
            self.channel = await self.connection.channel()
            
            # Declare exchange (Topic type for routing)
            self.exchange = await self.channel.declare_exchange(
                settings.sheetprocessing_exchange,
                aio_pika.ExchangeType.TOPIC,
                durable=True
            )
            
            logger.info(
                f"RabbitMQ publisher connected to exchange: {settings.sheetprocessing_exchange}"
            )
            
        except Exception as e:
            logger.error(f"Failed to connect to RabbitMQ: {e}", exc_info=True)
            raise PublisherError(f"RabbitMQ connection failed: {e}")
    
    async def disconnect(self):
        """Close RabbitMQ connection."""
        try:
            if self.channel:
                await self.channel.close()
            if self.connection:
                await self.connection.close()
            logger.info("RabbitMQ publisher disconnected")
        except Exception as e:
            logger.warning(f"Error during RabbitMQ disconnect: {e}")
    
    async def publish_event(self, event: SheetPreviewGeneratedEvent):
        """
        Publish SheetPreviewGeneratedEvent to RabbitMQ.
        
        Args:
            event: Event to publish
            
        Raises:
            PublisherError: If publishing fails
        """
        if not self.exchange:
            raise PublisherError("Publisher not connected. Call connect() first.")
        
        try:
            # Convert event to JSON with camelCase keys
            event_dict = event.model_dump(by_alias=True, mode='json')
            
            # Convert datetime objects to ISO format strings
            if 'processedAt' in event_dict:
                event_dict['processedAt'] = event_dict['processedAt'].isoformat()
            
            message_body = json.dumps(event_dict)
            
            logger.info(
                f"Publishing SheetPreviewGeneratedEvent for leadsheet {event.leadsheet_id}, "
                f"success={event.success}"
            )
            logger.debug(f"Event payload: {message_body}")
            
            # Create message
            message = aio_pika.Message(
                body=message_body.encode('utf-8'),
                content_type='application/json',
                delivery_mode=aio_pika.DeliveryMode.PERSISTENT,
                headers={
                    'event_type': 'SheetPreviewGeneratedEvent',
                    'leadsheet_id': str(event.leadsheet_id),
                    'success': str(event.success).lower(),
                    'processor_version': event.processor_version
                }
            )
            
            # Publish with routing key
            routing_key = "sheet.preview.generated"
            await self.exchange.publish(message, routing_key=routing_key)
            
            logger.info(
                f"Successfully published event to {settings.sheetprocessing_exchange} "
                f"with routing key '{routing_key}'"
            )
            
        except Exception as e:
            logger.error(
                f"Failed to publish event for leadsheet {event.leadsheet_id}: {e}",
                exc_info=True
            )
            raise PublisherError(f"Event publishing failed: {e}")
    
    async def health_check(self) -> bool:
        """
        Check if publisher connection is healthy.
        
        Returns:
            True if healthy, False otherwise
        """
        try:
            return (
                self.connection is not None and
                not self.connection.is_closed and
                self.channel is not None and
                not self.channel.is_closed
            )
        except Exception:
            return False
