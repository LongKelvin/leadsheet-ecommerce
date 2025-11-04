"""
Event publishing for SheetImageService.

Publishes processing completion events to RabbitMQ for downstream services.
"""

import asyncio
import json
import logging
from dataclasses import dataclass, asdict
from datetime import datetime
from typing import Dict, Any, Optional
from uuid import UUID

import aio_pika
from aio_pika import Message, Connection, Channel, Exchange
from aio_pika.exceptions import AMQPException

from app.config import get_settings

logger = logging.getLogger(__name__)


@dataclass
class SheetPreviewGeneratedEvent:
    """Event published when sheet preview generation completes."""
    
    event_id: str
    leadsheet_id: str
    thumbnail_key: str
    preview_keys: list[str]
    page_count: int
    processing_duration_ms: int
    processor_version: str
    generated_at: str
    event_type: str = "SheetPreviewGenerated"
    
    @classmethod
    def create(
        cls,
        event_id: str,
        leadsheet_id: UUID,
        thumbnail_key: str,
        preview_keys: list[str],
        page_count: int,
        processing_duration_ms: int,
        processor_version: str
    ) -> "SheetPreviewGeneratedEvent":
        """Create event with proper formatting."""
        return cls(
            event_id=event_id,
            leadsheet_id=str(leadsheet_id),
            thumbnail_key=thumbnail_key,
            preview_keys=preview_keys,
            page_count=page_count,
            processing_duration_ms=processing_duration_ms,
            processor_version=processor_version,
            generated_at=datetime.utcnow().isoformat() + "Z"
        )


class EventPublisher:
    """
    RabbitMQ event publisher for processing completion events.
    
    Publishes SheetPreviewGeneratedEvent to downstream services when
    PDF processing completes successfully.
    """
    
    def __init__(self):
        self.settings = get_settings()
        self._connection: Optional[Connection] = None
        self._channel: Optional[Channel] = None
        self._exchange: Optional[Exchange] = None
        self._is_connected = False
        
    async def connect(self) -> None:
        """Establish RabbitMQ connection and declare exchange."""
        try:
            logger.info(f"Connecting to RabbitMQ at {self.settings.rabbitmq_host}:{self.settings.rabbitmq_port}")
            
            self._connection = await aio_pika.connect_robust(
                host=self.settings.rabbitmq_host,
                port=self.settings.rabbitmq_port,
                login=self.settings.rabbitmq_user,
                password=self.settings.rabbitmq_pass,
                heartbeat=30,
                blocked_connection_timeout=30
            )
            
            self._channel = await self._connection.channel()
            await self._channel.set_qos(prefetch_count=1)
            
            # Declare exchange for publishing events
            self._exchange = await self._channel.declare_exchange(
                name=self.settings.rabbitmq_publish_exchange,
                type="fanout",
                durable=True
            )
            
            self._is_connected = True
            logger.info(f"Connected to RabbitMQ, exchange: {self.settings.rabbitmq_publish_exchange}")
            
        except AMQPException as e:
            logger.error(f"Failed to connect to RabbitMQ: {e}")
            self._is_connected = False
            raise
        except Exception as e:
            logger.error(f"Unexpected error connecting to RabbitMQ: {e}")
            self._is_connected = False
            raise
    
    async def disconnect(self) -> None:
        """Close RabbitMQ connection gracefully."""
        if self._connection and not self._connection.is_closed:
            await self._connection.close()
            logger.info("Disconnected from RabbitMQ")
        
        self._connection = None
        self._channel = None
        self._exchange = None
        self._is_connected = False
    
    async def publish_event(self, event: SheetPreviewGeneratedEvent) -> None:
        """
        Publish event to RabbitMQ exchange.
        
        Args:
            event: SheetPreviewGeneratedEvent to publish
            
        Raises:
            AMQPException: If publishing fails
        """
        if not self._is_connected or not self._exchange:
            logger.warning("Publisher not connected, attempting to reconnect...")
            await self.connect()
        
        try:
            # Convert event to JSON
            event_dict = asdict(event)
            message_body = json.dumps(event_dict, ensure_ascii=False)
            
            # Create message with headers
            message = Message(
                body=message_body.encode('utf-8'),
                headers={
                    "event_type": event.event_type,
                    "leadsheet_id": event.leadsheet_id,
                    "event_id": event.event_id,
                    "publisher": "SheetImageService",
                    "published_at": datetime.utcnow().isoformat() + "Z"
                },
                content_type="application/json",
                delivery_mode=2  # Persistent
            )
            
            # Publish to exchange
            await self._exchange.publish(
                message=message,
                routing_key=""  # Fanout exchange ignores routing key
            )
            
            logger.info(f"Published SheetPreviewGeneratedEvent for leadsheet {event.leadsheet_id}")
            
        except Exception as e:
            logger.error(f"Failed to publish event for leadsheet {event.leadsheet_id}: {e}")
            raise
    
    async def publish_sheet_preview_generated(
        self,
        event_id: str,
        leadsheet_id: UUID,
        thumbnail_key: str,
        preview_keys: list[str],
        page_count: int,
        processing_duration_ms: int,
        processor_version: str
    ) -> None:
        """
        Convenience method to publish sheet preview generated event.
        
        Args:
            event_id: Unique event identifier
            leadsheet_id: UUID of processed leadsheet
            thumbnail_key: Storage key for generated thumbnail
            preview_keys: List of storage keys for preview pages
            page_count: Total pages in original PDF
            processing_duration_ms: Processing time in milliseconds
            processor_version: Version of processor used
        """
        event = SheetPreviewGeneratedEvent.create(
            event_id=event_id,
            leadsheet_id=leadsheet_id,
            thumbnail_key=thumbnail_key,
            preview_keys=preview_keys,
            page_count=page_count,
            processing_duration_ms=processing_duration_ms,
            processor_version=processor_version
        )
        
        await self.publish_event(event)
    
    @property
    def is_connected(self) -> bool:
        """Check if publisher is connected to RabbitMQ."""
        return self._is_connected and self._connection and not self._connection.is_closed
    
    async def health_check(self) -> Dict[str, Any]:
        """
        Perform health check on RabbitMQ connection.
        
        Returns:
            Dictionary with health status and connection info
        """
        try:
            if not self.is_connected:
                return {
                    "status": "unhealthy",
                    "connected": False,
                    "error": "Not connected to RabbitMQ"
                }
            
            # Test channel by checking if it's open
            if self._channel and not self._channel.is_closed:
                return {
                    "status": "healthy",
                    "connected": True,
                    "exchange": self.settings.rabbitmq_publish_exchange,
                    "host": f"{self.settings.rabbitmq_host}:{self.settings.rabbitmq_port}"
                }
            else:
                return {
                    "status": "unhealthy",
                    "connected": False,
                    "error": "Channel is closed"
                }
                
        except Exception as e:
            return {
                "status": "unhealthy",
                "connected": False,
                "error": str(e)
            }


# Global publisher instance
_publisher: Optional[EventPublisher] = None


async def get_publisher() -> EventPublisher:
    """Get global event publisher instance."""
    global _publisher
    if _publisher is None:
        _publisher = EventPublisher()
        await _publisher.connect()
    return _publisher


async def cleanup_publisher():
    """Cleanup global publisher on shutdown."""
    global _publisher
    if _publisher:
        await _publisher.disconnect()
        _publisher = None