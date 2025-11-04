"""
Unit tests for event publisher functionality
"""

import pytest
import asyncio
import json
from unittest.mock import Mock, patch, AsyncMock
from uuid import UUID
from datetime import datetime
from app.messaging.publisher import EventPublisher


class TestEventPublisher:
    """Test cases for event publisher."""

    @pytest.fixture
    def event_publisher(self, test_settings):
        """Create event publisher instance for testing."""
        return EventPublisher(test_settings)

    @pytest.mark.asyncio
    async def test_connect_success(self, event_publisher):
        """Test successful connection to RabbitMQ."""
        with patch('aio_pika.connect_robust') as mock_connect:
            mock_connection = AsyncMock()
            mock_channel = AsyncMock()
            mock_exchange = AsyncMock()
            
            mock_connect.return_value = mock_connection
            mock_connection.channel.return_value = mock_channel
            mock_channel.declare_exchange.return_value = mock_exchange
            
            await event_publisher.connect()
            
            # Verify connection setup
            assert event_publisher.connection == mock_connection
            assert event_publisher.channel == mock_channel
            assert event_publisher.exchange == mock_exchange
            
            # Verify RabbitMQ URL construction
            expected_url = f"amqp://{event_publisher.settings.rabbitmq_user}:{event_publisher.settings.rabbitmq_password}@{event_publisher.settings.rabbitmq_host}:{event_publisher.settings.rabbitmq_port}/"
            mock_connect.assert_called_once_with(expected_url)

    @pytest.mark.asyncio
    async def test_connect_failure(self, event_publisher):
        """Test connection failure handling."""
        with patch('aio_pika.connect_robust') as mock_connect:
            mock_connect.side_effect = Exception("Connection failed")
            
            with pytest.raises(Exception) as exc_info:
                await event_publisher.connect()
            
            assert "Connection failed" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_disconnect_success(self, event_publisher):
        """Test successful disconnection."""
        # Setup mock connection
        mock_connection = AsyncMock()
        event_publisher.connection = mock_connection
        
        await event_publisher.disconnect()
        
        mock_connection.close.assert_called_once()
        assert event_publisher.connection is None
        assert event_publisher.channel is None
        assert event_publisher.exchange is None

    @pytest.mark.asyncio
    async def test_disconnect_without_connection(self, event_publisher):
        """Test disconnect when not connected."""
        # Should not raise error
        await event_publisher.disconnect()
        
        assert event_publisher.connection is None

    @pytest.mark.asyncio
    async def test_publish_sheet_preview_generated_success(self, event_publisher):
        """Test successful publishing of sheet preview generated event."""
        # Setup mock connection
        mock_exchange = AsyncMock()
        event_publisher.exchange = mock_exchange
        
        # Test data
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        thumbnail_url = "http://example.com/thumbnail.jpg"
        preview_urls = [
            "http://example.com/preview1.png",
            "http://example.com/preview2.png"
        ]
        
        await event_publisher.publish_sheet_preview_generated(
            leadsheet_id, thumbnail_url, preview_urls
        )
        
        # Verify exchange publish was called
        mock_exchange.publish.assert_called_once()
        
        # Get the published message
        call_args = mock_exchange.publish.call_args
        message = call_args[0][0]
        routing_key = call_args[1]['routing_key']
        
        # Verify routing key
        assert routing_key == "sheet.preview.generated"
        
        # Parse and verify message content
        message_body = json.loads(message.body.decode())
        
        assert message_body['leadsheet_id'] == str(leadsheet_id)
        assert message_body['thumbnail_url'] == thumbnail_url
        assert message_body['preview_urls'] == preview_urls
        assert 'event_id' in message_body
        assert 'occurred_at' in message_body
        assert message_body['event_type'] == "SheetPreviewGeneratedEvent"

    @pytest.mark.asyncio
    async def test_publish_sheet_preview_generated_not_connected(self, event_publisher):
        """Test publishing when not connected."""
        # No connection setup
        assert event_publisher.exchange is None
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with pytest.raises(RuntimeError) as exc_info:
            await event_publisher.publish_sheet_preview_generated(
                leadsheet_id, "thumbnail.jpg", ["preview1.png"]
            )
        
        assert "Not connected to RabbitMQ" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_publish_sheet_preview_generated_exchange_error(self, event_publisher):
        """Test handling exchange publish error."""
        # Setup mock connection with error
        mock_exchange = AsyncMock()
        mock_exchange.publish.side_effect = Exception("Publish failed")
        event_publisher.exchange = mock_exchange
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with pytest.raises(Exception) as exc_info:
            await event_publisher.publish_sheet_preview_generated(
                leadsheet_id, "thumbnail.jpg", ["preview1.png"]
            )
        
        assert "Publish failed" in str(exc_info.value)

    def test_event_publisher_initialization(self, event_publisher, test_settings):
        """Test event publisher initialization."""
        assert event_publisher.settings == test_settings
        assert event_publisher.connection is None
        assert event_publisher.channel is None
        assert event_publisher.exchange is None

    @pytest.mark.asyncio
    async def test_event_message_structure(self, event_publisher):
        """Test that published event has correct message structure."""
        # Setup mock exchange
        mock_exchange = AsyncMock()
        event_publisher.exchange = mock_exchange
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        thumbnail_url = "http://example.com/thumb.jpg"
        preview_urls = ["http://example.com/p1.png", "http://example.com/p2.png"]
        
        await event_publisher.publish_sheet_preview_generated(
            leadsheet_id, thumbnail_url, preview_urls
        )
        
        # Get the published message
        call_args = mock_exchange.publish.call_args
        message = call_args[0][0]
        
        # Parse message
        message_body = json.loads(message.body.decode())
        
        # Verify required fields
        required_fields = [
            'event_id', 'occurred_at', 'event_type', 
            'leadsheet_id', 'thumbnail_url', 'preview_urls'
        ]
        
        for field in required_fields:
            assert field in message_body, f"Missing required field: {field}"
        
        # Verify field types
        assert isinstance(UUID(message_body['event_id']), UUID)
        assert isinstance(datetime.fromisoformat(message_body['occurred_at']), datetime)
        assert isinstance(message_body['preview_urls'], list)

    @pytest.mark.asyncio
    async def test_publish_with_empty_preview_urls(self, event_publisher):
        """Test publishing event with empty preview URLs."""
        # Setup mock exchange
        mock_exchange = AsyncMock()
        event_publisher.exchange = mock_exchange
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        thumbnail_url = "http://example.com/thumb.jpg"
        preview_urls = []  # Empty list
        
        await event_publisher.publish_sheet_preview_generated(
            leadsheet_id, thumbnail_url, preview_urls
        )
        
        # Should still publish successfully
        mock_exchange.publish.assert_called_once()
        
        # Verify message content
        call_args = mock_exchange.publish.call_args
        message = call_args[0][0]
        message_body = json.loads(message.body.decode())
        
        assert message_body['preview_urls'] == []