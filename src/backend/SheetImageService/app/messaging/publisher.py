"""
Event publishing for SheetImageService.

Publishes processing completion events to RabbitMQ for downstream .NET services.
Uses Pydantic models for cross-language compatibility.
"""

import json
import logging
from datetime import datetime
from typing import Optional

import aio_pika
from aio_pika import Message, Connection, Channel, Exchange
from aio_pika.exceptions import AMQPException

from app.core.config import settings
from app.models.events import SheetPreviewGeneratedEvent

logger = logging.getLogger(__name__)


class PublisherError(Exception):
    """Raised when event publishing fails."""
    pass


class EventPublisher:
    """
    RabbitMQ event publisher for processing completion events.
    
    Publishes SheetPreviewGeneratedEvent to downstream .NET services when
    PDF processing completes successfully.
    
    Uses TOPIC exchange for flexible routing to multiple .NET microservices.
    """
    
    def __init__(self):
        """Initialize publisher with configuration."""
        self.connection: Optional[Connection] = None
        self.channel: Optional[Channel] = None
        self.exchange: Optional[Exchange] = None
        
    async def connect(self) -> None:
        """Establish RabbitMQ connection and declare exchange."""
        try:
            logger.info(
                f"Connecting to RabbitMQ: {settings.rabbitmq_host}:{settings.rabbitmq_port}"
            )
            
            # Create robust connection (auto-reconnect)
            self.connection = await aio_pika.connect_robust(
                host=settings.rabbitmq_host,
                port=settings.rabbitmq_port,
                login=settings.rabbitmq_user,
                password=settings.rabbitmq_password,
                virtualhost=settings.rabbitmq_vhost,
                heartbeat=60,
                blocked_connection_timeout=300
            )
            
            # Create channel
            self.channel = await self.connection.channel()
            await self.channel.set_qos(prefetch_count=1)
            
            # Declare TOPIC exchange for routing to .NET services
            self.exchange = await self.channel.declare_exchange(
                name=settings.sheetprocessing_exchange,
                type=aio_pika.ExchangeType.TOPIC,
                durable=True
            )
            
            logger.info(
                f"RabbitMQ publisher connected to exchange: {settings.sheetprocessing_exchange}"
            )
            
        except AMQPException as e:
            logger.error(f"Failed to connect to RabbitMQ (AMQP): {e}", exc_info=True)
            raise PublisherError(f"RabbitMQ connection failed: {e}") from e
        except Exception as e:
            logger.error(f"Failed to connect to RabbitMQ: {e}", exc_info=True)
            raise PublisherError(f"Unexpected connection error: {e}") from e
    
    async def disconnect(self) -> None:
        """Close RabbitMQ connection gracefully."""
        try:
            if self.channel and not self.channel.is_closed:
                await self.channel.close()
            if self.connection and not self.connection.is_closed:
                await self.connection.close()
            logger.info("RabbitMQ publisher disconnected")
        except Exception as e:
            logger.warning(f"Error during RabbitMQ disconnect: {e}")
    
    async def publish_event(
        self,
        event: SheetPreviewGeneratedEvent,
        routing_key: str = "sheet.preview.generated"
    ) -> None:
        """
        Publish SheetPreviewGeneratedEvent to RabbitMQ for .NET services.
        
        Args:
            event: Event to publish (Pydantic model with camelCase aliases)
            routing_key: Topic routing key for .NET services
            
        Raises:
            PublisherError: If publishing fails
        """
        if not self.exchange:
            raise PublisherError("Publisher not connected. Call connect() first.")
        
        try:
            # Convert Pydantic model to JSON with camelCase for .NET
            event_dict = event.model_dump(by_alias=True, mode='json')
            
            # Handle datetime serialization
            if 'processedAt' in event_dict and isinstance(event_dict['processedAt'], datetime):
                event_dict['processedAt'] = event_dict['processedAt'].isoformat()
            
            message_body = json.dumps(event_dict)
            
            logger.info(
                f"Publishing SheetPreviewGeneratedEvent for leadsheet {event.leadsheet_id}, "
                f"success={event.success}"
            )
            logger.debug(f"Event payload: {message_body}")
            
            # Create persistent message with headers for .NET services
            message = Message(
                body=message_body.encode('utf-8'),
                content_type='application/json',
                delivery_mode=aio_pika.DeliveryMode.PERSISTENT,
                headers={
                    'event_type': 'SheetPreviewGeneratedEvent',
                    'leadsheet_id': str(event.leadsheet_id),
                    'success': str(event.success).lower(),
                    'processor_version': event.processor_version,
                    'publisher': 'SheetImageService',
                    'published_at': datetime.utcnow().isoformat()
                }
            )
            
            # Publish to TOPIC exchange with routing key
            await self.exchange.publish(
                message=message,
                routing_key=routing_key
            )
            
            logger.info(
                f"Successfully published event to {settings.sheetprocessing_exchange} "
                f"with routing key '{routing_key}'"
            )
            
        except Exception as e:
            logger.error(
                f"Failed to publish event for leadsheet {event.leadsheet_id}: {e}",
                exc_info=True
            )
            raise PublisherError(f"Event publishing failed: {e}") from e
    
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