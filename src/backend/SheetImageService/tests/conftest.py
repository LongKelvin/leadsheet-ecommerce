"""
Test configuration and fixtures
"""

import os
import pytest
import asyncio
from typing import AsyncGenerator
import tempfile
from unittest.mock import Mock, AsyncMock
from app.core.config import Settings
from app.services.storage_service import StorageService
from app.services.pdf_processor import PDFProcessor
from app.messaging.publisher import EventPublisher


@pytest.fixture(scope="session")
def event_loop():
    """Create an instance of the default event loop for the test session."""
    loop = asyncio.get_event_loop_policy().new_event_loop()
    yield loop
    loop.close()


@pytest.fixture
def test_settings():
    """Test configuration settings."""
    return Settings(
        service_name="SheetImageService-Test",
        rabbitmq_host="localhost",
        rabbitmq_port=5672,
        rabbitmq_user="test",
        rabbitmq_password="test",
        filestorage_exchange="test.filestorage.events",
        sheetprocessing_exchange="test.sheetprocessing.events",
        rabbitmq_queue="test.sheetimage.file.uploaded",
        minio_endpoint="localhost:9000",
        minio_access_key="testkey",
        minio_secret_key="testsecret",
        minio_bucket="test-leadsheet-files",
        processor_version="1.0.0-test",
        thumbnail_width=300,
        thumbnail_height=400,
        preview_pages=3
    )


@pytest.fixture
def mock_storage_service():
    """Mock storage service for testing."""
    storage = Mock(spec=StorageService)
    storage.download_file = AsyncMock(return_value=b"mock_pdf_data")
    storage.upload_file = AsyncMock(return_value="mock_object_key")
    storage.generate_object_key = AsyncMock(return_value="test/object/key.jpg")
    storage.get_public_url = AsyncMock(return_value="http://test.example.com/file.jpg")
    storage.check_connection = AsyncMock(return_value=True)
    return storage


@pytest.fixture
def mock_pdf_processor():
    """Mock PDF processor for testing."""
    processor = Mock(spec=PDFProcessor)
    processor.process_leadsheet = AsyncMock(return_value={
        "thumbnail": b"mock_thumbnail_data",
        "previews": [b"mock_preview_1", b"mock_preview_2", b"mock_preview_3"]
    })
    return processor


@pytest.fixture
def mock_event_publisher():
    """Mock event publisher for testing."""
    publisher = Mock(spec=EventPublisher)
    publisher.publish_sheet_preview_generated = AsyncMock()
    publisher.connect = AsyncMock()
    publisher.disconnect = AsyncMock()
    return publisher


@pytest.fixture
def sample_pdf_bytes():
    """Sample PDF file content for testing."""
    # Simple PDF content for testing
    return b"""%PDF-1.4
1 0 obj
<<
/Type /Catalog
/Pages 2 0 R
>>
endobj

2 0 obj
<<
/Type /Pages
/Kids [3 0 R]
/Count 1
>>
endobj

3 0 obj
<<
/Type /Page
/Parent 2 0 R
/MediaBox [0 0 612 792]
/Contents 4 0 R
/Resources <<
/Font <<
/F1 5 0 R
>>
>>
>>
endobj

4 0 obj
<<
/Length 44
>>
stream
BT
/F1 12 Tf
100 700 Td
(Sample Sheet Music) Tj
ET
endstream
endobj

5 0 obj
<<
/Type /Font
/Subtype /Type1
/BaseFont /Helvetica
>>
endobj

xref
0 6
0000000000 65535 f 
0000000010 00000 n 
0000000053 00000 n 
0000000125 00000 n 
0000000348 00000 n 
0000000443 00000 n 
trailer
<<
/Size 6
/Root 1 0 R
>>
startxref
540
%%EOF"""


@pytest.fixture
def temp_file():
    """Temporary file fixture."""
    with tempfile.NamedTemporaryFile(delete=False) as tmp_file:
        yield tmp_file.name
    # Cleanup
    if os.path.exists(tmp_file.name):
        os.unlink(tmp_file.name)