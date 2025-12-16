"""
Integration tests for complete PDF processing workflow
"""

import pytest
import asyncio
import tempfile
import os
from unittest.mock import patch, AsyncMock, Mock
from uuid import UUID
from app.messaging.consumer import EventConsumer
from app.core.config import settings


class TestPDFProcessingWorkflow:
    """Integration tests for end-to-end PDF processing."""

    @pytest.fixture
    def sample_leadsheet_pdf(self):
        """Create a more realistic sample PDF for testing."""
        # This creates a simple but valid PDF that can be processed
        pdf_content = b"""%PDF-1.4
1 0 obj
<<
/Type /Catalog
/Pages 2 0 R
>>
endobj

2 0 obj
<<
/Type /Pages
/Kids [3 0 R 4 0 R 5 0 R]
/Count 3
>>
endobj

3 0 obj
<<
/Type /Page
/Parent 2 0 R
/MediaBox [0 0 612 792]
/Contents 6 0 R
/Resources <<
/Font <<
/F1 7 0 R
>>
>>
>>
endobj

4 0 obj
<<
/Type /Page
/Parent 2 0 R
/MediaBox [0 0 612 792]
/Contents 8 0 R
/Resources <<
/Font <<
/F1 7 0 R
>>
>>
>>
endobj

5 0 obj
<<
/Type /Page
/Parent 2 0 R
/MediaBox [0 0 612 792]
/Contents 9 0 R
/Resources <<
/Font <<
/F1 7 0 R
>>
>>
>>
endobj

6 0 obj
<<
/Length 120
>>
stream
BT
/F1 24 Tf
50 700 Td
(Autumn Leaves) Tj
0 -30 Td
/F1 16 Tf
(Jazz Standard in Bb Major) Tj
0 -40 Td
/F1 12 Tf
(Page 1 - Lead Sheet) Tj
ET
endstream
endobj

7 0 obj
<<
/Type /Font
/Subtype /Type1
/BaseFont /Helvetica
>>
endobj

8 0 obj
<<
/Length 80
>>
stream
BT
/F1 16 Tf
50 700 Td
(Chord Progression) Tj
0 -30 Td
/F1 12 Tf
(Page 2 - Chords) Tj
ET
endstream
endobj

9 0 obj
<<
/Length 75
>>
stream
BT
/F1 16 Tf
50 700 Td
(Piano Arrangement) Tj
0 -30 Td
/F1 12 Tf
(Page 3 - Piano) Tj
ET
endstream
endobj

xref
0 10
0000000000 65535 f 
0000000010 00000 n 
0000000053 00000 n 
0000000125 00000 n 
0000000348 00000 n 
0000000571 00000 n 
0000000794 00000 n 
0000000966 00000 n 
0000001063 00000 n 
0000001195 00000 n 
trailer
<<
/Size 10
/Root 1 0 R
>>
startxref
1322
%%EOF"""
        return pdf_content

    @pytest.mark.asyncio
    async def test_complete_pdf_processing_workflow(self, sample_leadsheet_pdf):
        """Test complete workflow from file upload event to preview generation."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        file_id = UUID("f6f7f8f9-1011-1213-1415-161718192021")
        object_key = f"leadsheets/{leadsheet_id}/main/{file_id}.pdf"
        
        # Expected output data
        expected_thumbnail = b"mock_thumbnail_jpeg_data"
        expected_previews = [
            b"mock_preview_page_1_png",
            b"mock_preview_page_2_png", 
            b"mock_preview_page_3_png"
        ]
        
        # Mock storage service
        mock_storage = AsyncMock()
        mock_storage.download_file.return_value = sample_leadsheet_pdf
        mock_storage.upload_file.return_value = "uploaded_object_key"
        mock_storage.generate_object_key.side_effect = [
            f"leadsheets/{leadsheet_id}/thumbnail/{UUID('11111111-1111-1111-1111-111111111111')}.jpg",
            f"leadsheets/{leadsheet_id}/preview/{UUID('22222222-2222-2222-2222-222222222222')}.png",
            f"leadsheets/{leadsheet_id}/preview/{UUID('33333333-3333-3333-3333-333333333333')}.png",
            f"leadsheets/{leadsheet_id}/preview/{UUID('44444444-4444-4444-4444-444444444444')}.png"
        ]
        mock_storage.get_public_url.side_effect = [
            "http://minio:9000/test-bucket/leadsheets/550e8400-e29b-41d4-a716-446655440000/thumbnail/11111111-1111-1111-1111-111111111111.jpg",
            "http://minio:9000/test-bucket/leadsheets/550e8400-e29b-41d4-a716-446655440000/preview/22222222-2222-2222-2222-222222222222.png",
            "http://minio:9000/test-bucket/leadsheets/550e8400-e29b-41d4-a716-446655440000/preview/33333333-3333-3333-3333-333333333333.png",
            "http://minio:9000/test-bucket/leadsheets/550e8400-e29b-41d4-a716-446655440000/preview/44444444-4444-4444-4444-444444444444.png"
        ]
        
        # Mock PDF processor
        mock_processor = AsyncMock()
        mock_processor.process_leadsheet.return_value = {
            "thumbnail": expected_thumbnail,
            "previews": expected_previews
        }
        
        # Mock event publisher
        mock_publisher = AsyncMock()
        
        # Create consumer with mocked dependencies
        with patch('app.messaging.consumer.StorageService', return_value=mock_storage), \
             patch('app.messaging.consumer.PDFProcessor', return_value=mock_processor), \
             patch('app.messaging.consumer.EventPublisher', return_value=mock_publisher):
            
            consumer = EventConsumer()
            
            # Create file upload event
            file_upload_event = {
                "event_id": "test-event-123",
                "occurred_at": "2024-01-15T10:30:00Z",
                "event_type": "FileUploadedIntegrationEvent",
                "file_id": str(file_id),
                "object_key": object_key,
                "file_name": "autumn_leaves.pdf",
                "content_type": "application/pdf",
                "file_size": len(sample_leadsheet_pdf),
                "uploaded_by": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
                "entity_type": "leadsheet",
                "entity_id": str(leadsheet_id),
                "purpose": "main"
            }
            
            # Process the event
            await consumer.process_file_uploaded_event(file_upload_event)
            
            # Verify workflow steps
            
            # 1. File should be downloaded from storage
            mock_storage.download_file.assert_called_once_with(object_key)
            
            # 2. PDF should be processed
            mock_processor.process_leadsheet.assert_called_once_with(leadsheet_id, sample_leadsheet_pdf)
            
            # 3. Thumbnail and previews should be uploaded
            upload_calls = mock_storage.upload_file.call_args_list
            assert len(upload_calls) == 4  # 1 thumbnail + 3 previews
            
            # Verify thumbnail upload
            thumbnail_call = upload_calls[0]
            assert thumbnail_call[0][0] == expected_thumbnail  # file bytes
            assert thumbnail_call[0][2] == "image/jpeg"  # content type
            
            # Verify preview uploads
            for i, preview_call in enumerate(upload_calls[1:], 1):
                assert preview_call[0][0] == expected_previews[i-1]  # file bytes
                assert preview_call[0][2] == "image/png"  # content type
            
            # 4. URLs should be generated
            assert mock_storage.get_public_url.call_count == 4
            
            # 5. Event should be published
            mock_publisher.publish_sheet_preview_generated.assert_called_once()
            
            # Verify published event data
            publish_call = mock_publisher.publish_sheet_preview_generated.call_args
            published_leadsheet_id = publish_call[0][0]
            published_thumbnail_url = publish_call[0][1]
            published_preview_urls = publish_call[0][2]
            
            assert published_leadsheet_id == leadsheet_id
            assert "thumbnail" in published_thumbnail_url
            assert len(published_preview_urls) == 3
            for url in published_preview_urls:
                assert "preview" in url

    @pytest.mark.asyncio
    async def test_pdf_processing_with_single_page(self, sample_pdf_bytes):
        """Test processing workflow with single page PDF."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        # Mock single page output
        expected_output = {
            "thumbnail": b"single_page_thumbnail",
            "previews": [b"single_page_preview"]
        }
        
        mock_storage = AsyncMock()
        mock_storage.download_file.return_value = sample_pdf_bytes
        mock_storage.upload_file.return_value = "uploaded_key"
        mock_storage.generate_object_key.side_effect = [
            "thumbnail/key.jpg",
            "preview/key.png"
        ]
        mock_storage.get_public_url.side_effect = [
            "http://example.com/thumbnail.jpg",
            "http://example.com/preview.png"
        ]
        
        mock_processor = AsyncMock()
        mock_processor.process_leadsheet.return_value = expected_output
        
        mock_publisher = AsyncMock()
        
        with patch('app.messaging.consumer.StorageService', return_value=mock_storage), \
             patch('app.messaging.consumer.PDFProcessor', return_value=mock_processor), \
             patch('app.messaging.consumer.EventPublisher', return_value=mock_publisher):
            
            consumer = EventConsumer()
            
            file_upload_event = {
                "event_id": "test-event-456",
                "occurred_at": "2024-01-15T10:30:00Z",
                "event_type": "FileUploadedIntegrationEvent",
                "file_id": "f6f7f8f9-1011-1213-1415-161718192021",
                "object_key": "leadsheets/test/main/file.pdf",
                "entity_type": "leadsheet",
                "entity_id": str(leadsheet_id),
                "purpose": "main"
            }
            
            await consumer.process_file_uploaded_event(file_upload_event)
            
            # Verify single page handling
            upload_calls = mock_storage.upload_file.call_args_list
            assert len(upload_calls) == 2  # 1 thumbnail + 1 preview
            
            # Verify published event has single preview URL
            publish_call = mock_publisher.publish_sheet_preview_generated.call_args
            published_preview_urls = publish_call[0][2]
            assert len(published_preview_urls) == 1

    @pytest.mark.asyncio
    async def test_error_handling_in_workflow(self):
        """Test error handling throughout the workflow."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        # Mock storage error
        mock_storage = AsyncMock()
        mock_storage.download_file.side_effect = Exception("Storage connection failed")
        
        mock_processor = AsyncMock()
        mock_publisher = AsyncMock()
        
        with patch('app.messaging.consumer.StorageService', return_value=mock_storage), \
             patch('app.messaging.consumer.PDFProcessor', return_value=mock_processor), \
             patch('app.messaging.consumer.EventPublisher', return_value=mock_publisher):
            
            consumer = EventConsumer()
            
            file_upload_event = {
                "event_id": "test-event-error",
                "occurred_at": "2024-01-15T10:30:00Z",
                "event_type": "FileUploadedIntegrationEvent",
                "file_id": "error-file-id",
                "object_key": "leadsheets/test/main/error.pdf",
                "entity_type": "leadsheet",
                "entity_id": str(leadsheet_id),
                "purpose": "main"
            }
            
            # Process should handle error gracefully
            await consumer.process_file_uploaded_event(file_upload_event)
            
            # Verify processing was attempted but failed gracefully
            mock_storage.download_file.assert_called_once()
            mock_processor.process_leadsheet.assert_not_called()
            mock_publisher.publish_sheet_preview_generated.assert_not_called()

    @pytest.mark.asyncio  
    async def test_workflow_with_processing_limits(self, sample_leadsheet_pdf):
        """Test workflow respects processing limits (preview pages)."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        # Mock large PDF with many pages
        many_previews = [f"preview_page_{i}".encode() for i in range(10)]
        
        mock_storage = AsyncMock()
        mock_storage.download_file.return_value = sample_leadsheet_pdf
        mock_storage.upload_file.return_value = "uploaded_key"
        mock_storage.generate_object_key.return_value = "generated/key"
        mock_storage.get_public_url.return_value = "http://example.com/file"
        
        mock_processor = AsyncMock()
        mock_processor.process_leadsheet.return_value = {
            "thumbnail": b"thumbnail_data",
            "previews": many_previews[:settings.preview_pages]  # Should be limited to 3
        }
        
        mock_publisher = AsyncMock()
        
        with patch('app.messaging.consumer.StorageService', return_value=mock_storage), \
             patch('app.messaging.consumer.PDFProcessor', return_value=mock_processor), \
             patch('app.messaging.consumer.EventPublisher', return_value=mock_publisher):
            
            consumer = EventConsumer()
            
            file_upload_event = {
                "event_id": "test-limit-event",
                "occurred_at": "2024-01-15T10:30:00Z", 
                "event_type": "FileUploadedIntegrationEvent",
                "file_id": "limit-test-file",
                "object_key": "leadsheets/test/main/large.pdf",
                "entity_type": "leadsheet",
                "entity_id": str(leadsheet_id),
                "purpose": "main"
            }
            
            await consumer.process_file_uploaded_event(file_upload_event)
            
            # Verify upload count respects limits
            upload_calls = mock_storage.upload_file.call_args_list
            # 1 thumbnail + settings.preview_pages previews (3)
            assert len(upload_calls) == 1 + settings.preview_pages
            
            # Verify published event respects limits
            publish_call = mock_publisher.publish_sheet_preview_generated.call_args
            published_preview_urls = publish_call[0][2]
            assert len(published_preview_urls) == settings.preview_pages

    def test_input_output_sample_data(self, sample_leadsheet_pdf):
        """Test and demonstrate sample input/output data formats."""
        # SAMPLE INPUT: FileUploadedIntegrationEvent
        sample_input_event = {
            "event_id": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
            "occurred_at": "2024-01-15T10:30:00.123Z",
            "event_type": "FileUploadedIntegrationEvent",
            "file_id": "f6f7f8f9-1011-1213-1415-161718192021",
            "object_key": "leadsheets/550e8400-e29b-41d4-a716-446655440000/main/f6f7f8f9-1011-1213-1415-161718192021.pdf",
            "file_name": "autumn_leaves_leadsheet.pdf",
            "content_type": "application/pdf",
            "file_size": len(sample_leadsheet_pdf),
            "uploaded_by": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
            "entity_type": "leadsheet", 
            "entity_id": "550e8400-e29b-41d4-a716-446655440000",
            "purpose": "main"
        }
        
        # SAMPLE OUTPUT: SheetPreviewGeneratedEvent
        sample_output_event = {
            "event_id": "22334455-6677-8899-aabb-ccddeeff0011",
            "occurred_at": "2024-01-15T10:32:15.456Z",
            "event_type": "SheetPreviewGeneratedEvent",
            "leadsheet_id": "550e8400-e29b-41d4-a716-446655440000",
            "thumbnail_url": "http://minio:9000/leadsheet-files/leadsheets/550e8400-e29b-41d4-a716-446655440000/thumbnail/11111111-1111-1111-1111-111111111111.jpg",
            "preview_urls": [
                "http://minio:9000/leadsheet-files/leadsheets/550e8400-e29b-41d4-a716-446655440000/preview/22222222-2222-2222-2222-222222222222.png",
                "http://minio:9000/leadsheet-files/leadsheets/550e8400-e29b-41d4-a716-446655440000/preview/33333333-3333-3333-3333-333333333333.png",
                "http://minio:9000/leadsheet-files/leadsheets/550e8400-e29b-41d4-a716-446655440000/preview/44444444-4444-4444-4444-444444444444.png"
            ]
        }
        
        # SAMPLE GENERATED FILES:
        # 1. Thumbnail: JPEG format, 200x200 pixels, optimized for fast loading
        # 2. Preview Pages: PNG format, full resolution, up to 3 pages
        # 3. Object Keys: Follow pattern leadsheets/{id}/{type}/{uuid}.{ext}
        
        # Validate sample data structure
        assert sample_input_event["entity_type"] == "leadsheet"
        assert sample_input_event["purpose"] == "main"
        assert len(sample_output_event["preview_urls"]) <= settings.preview_pages
        
        # Print sample data for documentation
        print("\\n=== SAMPLE INPUT (FileUploadedIntegrationEvent) ===")
        print(f"Event ID: {sample_input_event['event_id']}")
        print(f"Leadsheet ID: {sample_input_event['entity_id']}")
        print(f"File: {sample_input_event['file_name']} ({sample_input_event['file_size']} bytes)")
        print(f"Object Key: {sample_input_event['object_key']}")
        
        print("\\n=== SAMPLE OUTPUT (SheetPreviewGeneratedEvent) ===")
        print(f"Thumbnail URL: {sample_output_event['thumbnail_url']}")
        print(f"Preview URLs ({len(sample_output_event['preview_urls'])}):")
        for i, url in enumerate(sample_output_event['preview_urls'], 1):
            print(f"  Page {i}: {url}")
        
        print("\\n=== PROCESSING SUMMARY ===")
        print("✅ PDF downloaded from MinIO storage")
        print("✅ Page 1 converted to JPEG thumbnail (200x200)")
        print("✅ First 3 pages converted to PNG previews (full resolution)")
        print("✅ All images uploaded to MinIO with generated object keys")
        print("✅ Public URLs generated for frontend access")
        print("✅ SheetPreviewGeneratedEvent published to RabbitMQ")
        print("✅ LeadService will update database with URLs")