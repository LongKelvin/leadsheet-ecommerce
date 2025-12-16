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
        # Patch the global settings with test_settings
        with patch('app.messaging.publisher.settings', test_settings):
            publisher = EventPublisher()
            # Store test_settings for verification in tests
            publisher._test_settings = test_settings
            return publisher

    @pytest.mark.asyncio
    async def test_connect_success(self, event_publisher, test_settings):
        """Test successful connection to RabbitMQ."""
        with patch('app.messaging.publisher.settings', test_settings):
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
                
                # Verify connection called with named parameters (not URL string)
                mock_connect.assert_called_once_with(
                    host=test_settings.rabbitmq_host,
                    port=test_settings.rabbitmq_port,
                    login=test_settings.rabbitmq_user,
                    password=test_settings.rabbitmq_password,
                    virtualhost=test_settings.rabbitmq_vhost,
                    heartbeat=60,
                    blocked_connection_timeout=300
                )

    @pytest.mark.asyncio
    async def test_connect_failure(self, event_publisher, test_settings):
        """Test connection failure handling."""
        from app.messaging.publisher import PublisherError
        
        with patch('app.messaging.publisher.settings', test_settings):
            with patch('aio_pika.connect_robust') as mock_connect:
                mock_connect.side_effect = Exception("Connection failed")
                
                with pytest.raises(PublisherError) as exc_info:
                    await event_publisher.connect()
                
                # Error message is "Unexpected connection error" for generic exceptions
                assert "Unexpected connection error" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_disconnect_success(self, event_publisher):
        """Test successful disconnection."""
        # Setup mock connection and channel
        mock_connection = AsyncMock()
        mock_channel = AsyncMock()
        mock_connection.is_closed = False
        mock_channel.is_closed = False
        
        event_publisher.connection = mock_connection
        event_publisher.channel = mock_channel
        
        await event_publisher.disconnect()
        
        # Verify both channel and connection close were awaited
        mock_channel.close.assert_awaited_once()
        mock_connection.close.assert_awaited_once()
        # Note: disconnect() does not set connection/channel to None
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
        from app.models.events import SheetPreviewGeneratedEvent
        
        # Setup mock connection
        mock_exchange = AsyncMock()
        event_publisher.exchange = mock_exchange
        event_publisher.connection = AsyncMock()  # Set connection to not None
        event_publisher.channel = AsyncMock()
        
        # Test data
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        thumbnail_url = "http://example.com/thumbnail.jpg"
        # previewUrls is Dict[str, str], not list - page number to URL mapping
        preview_urls = {
            "page_1": "http://example.com/preview1.png",
            "page_2": "http://example.com/preview2.png"
        }

        # Create event using Pydantic model
        event = SheetPreviewGeneratedEvent(
            leadsheetId=leadsheet_id,
            thumbnailUrl=thumbnail_url,
            previewUrls=preview_urls
        )
        
        await event_publisher.publish_event(event)
        
        # Verify exchange publish was called
        mock_exchange.publish.assert_called_once()
        
        # Get the published message - publish() uses kwargs not positional args
        call_args = mock_exchange.publish.call_args
        message = call_args.kwargs['message']
        routing_key = call_args.kwargs['routing_key']
        
        # Verify routing key
        assert routing_key == "sheet.preview.generated"
        
        # Parse and verify message content (camelCase for .NET)
        message_body = json.loads(message.body.decode())
        
        assert message_body['leadsheetId'] == str(leadsheet_id)
        assert message_body['thumbnailUrl'] == thumbnail_url
        assert message_body['previewUrls'] == preview_urls
        assert 'eventId' in message_body
        assert 'occurredAt' in message_body
        assert message_body['eventType'] == "SheetPreviewGeneratedEvent"

    @pytest.mark.asyncio
    async def test_publish_sheet_preview_generated_not_connected(self, event_publisher):
        """Test publishing when not connected."""
        from app.models.events import SheetPreviewGeneratedEvent
        from app.messaging.publisher import PublisherError
        
        # No connection setup
        assert event_publisher.exchange is None
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        # previewUrls is Dict[str, str], not list
        event = SheetPreviewGeneratedEvent(
            leadsheetId=leadsheet_id,
            thumbnailUrl="thumbnail.jpg",
            previewUrls={"page_1": "preview1.png"}
        )
        
        with pytest.raises(PublisherError) as exc_info:
            await event_publisher.publish_event(event)
        
        # Error message is "Publisher not connected. Call connect() first."
        assert "Publisher not connected" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_publish_sheet_preview_generated_exchange_error(self, event_publisher):
        """Test handling exchange publish error."""
        from app.models.events import SheetPreviewGeneratedEvent
        from app.messaging.publisher import PublisherError
        
        # Setup mock connection with error
        mock_exchange = AsyncMock()
        mock_exchange.publish.side_effect = Exception("Publish failed")
        event_publisher.exchange = mock_exchange
        event_publisher.connection = AsyncMock()  # Set connection to not None
        event_publisher.channel = AsyncMock()
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        # previewUrls is Dict[str, str], not list
        event = SheetPreviewGeneratedEvent(
            leadsheetId=leadsheet_id,
            thumbnailUrl="thumbnail.jpg",
            previewUrls={"page_1": "preview1.png"}
        )
        
        with pytest.raises(PublisherError) as exc_info:
            await event_publisher.publish_event(event)
        
        # Error message is "Event publishing failed: <error>"
        assert "Event publishing failed" in str(exc_info.value)

    def test_event_publisher_initialization(self, event_publisher):
        """Test event publisher initialization."""
        # EventPublisher uses global settings, not instance settings
        assert event_publisher.connection is None
        assert event_publisher.channel is None
        assert event_publisher.exchange is None

    @pytest.mark.asyncio
    async def test_event_message_structure(self, event_publisher):
        """Test that published event has correct message structure."""
        from app.models.events import SheetPreviewGeneratedEvent
        
        # Setup mock exchange
        mock_exchange = AsyncMock()
        event_publisher.exchange = mock_exchange
        event_publisher.connection = AsyncMock()  # Set connection to not None
        event_publisher.channel = AsyncMock()
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        thumbnail_url = "http://example.com/thumb.jpg"
        # previewUrls is Dict[str, str], not list
        preview_urls = {
            "page_1": "http://example.com/p1.png",
            "page_2": "http://example.com/p2.png"
        }

        event = SheetPreviewGeneratedEvent(
            leadsheetId=leadsheet_id,
            thumbnailUrl=thumbnail_url,
            previewUrls=preview_urls
        )
        
        await event_publisher.publish_event(event)
        
        # Get the published message - publish() uses kwargs not positional args
        call_args = mock_exchange.publish.call_args
        message = call_args.kwargs['message']
        
        # Parse message (camelCase for .NET)
        message_body = json.loads(message.body.decode())
        
        # Verify required fields (camelCase)
        required_fields = [
            'eventId', 'occurredAt', 'eventType', 
            'leadsheetId', 'thumbnailUrl', 'previewUrls'
        ]
        
        for field in required_fields:
            assert field in message_body, f"Missing required field: {field}"
        
        # Verify field types
        assert isinstance(UUID(message_body['eventId']), UUID)
        assert isinstance(datetime.fromisoformat(message_body['occurredAt']), datetime)
        # previewUrls is Dict[str, str] not list
        assert isinstance(message_body['previewUrls'], dict)

    @pytest.mark.asyncio
    async def test_publish_with_empty_preview_urls(self, event_publisher):
        """Test publishing event with empty preview URLs."""
        from app.models.events import SheetPreviewGeneratedEvent
        
        # Setup mock exchange
        mock_exchange = AsyncMock()
        event_publisher.exchange = mock_exchange
        event_publisher.connection = AsyncMock()  # Set connection to not None
        event_publisher.channel = AsyncMock()
        
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        thumbnail_url = "http://example.com/thumb.jpg"
        preview_urls = {}  # Empty dict (previewUrls is Dict[str, str])

        event = SheetPreviewGeneratedEvent(
            leadsheetId=leadsheet_id,
            thumbnailUrl=thumbnail_url,
            previewUrls=preview_urls
        )
        
        await event_publisher.publish_event(event)
        
        # Should still publish successfully
        mock_exchange.publish.assert_called_once()
        
        # Verify message content (camelCase) - publish() uses kwargs not positional args
        call_args = mock_exchange.publish.call_args
        message = call_args.kwargs['message']
        message_body = json.loads(message.body.decode())
        
        # previewUrls is Dict[str, str], so empty is {} not []
        assert message_body['previewUrls'] == {}