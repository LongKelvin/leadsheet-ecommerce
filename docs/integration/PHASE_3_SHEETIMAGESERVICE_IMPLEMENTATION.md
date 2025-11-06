# Phase 3: SheetImageService Integration Implementation

**Status**: 🚀 Ready to Implement  
**Date**: 2024-01-15  
**Related**: Option C Public/Private Content Implementation

## 📋 Overview

This document details Phase 3 implementation to migrate SheetImageService from direct MinIO uploads to using FileStorageService API. This ensures:
- ✅ Consistent file management across all services
- ✅ Proper 202 Accepted status handling for async operations
- ✅ Centralized access control and URL generation
- ✅ Proper timeout handling for file operations

## 🎯 Objectives

1. **Remove direct MinIO coupling**: Replace `StorageService` direct uploads with FileStorageService API calls
2. **Handle 202 Accepted**: Accept both 201 (sync) and 202 (async) status codes
3. **Add timeout handling**: Implement 30s timeout for HTTP requests
4. **Update configuration**: Add `INTERNAL_GATEWAY_URL` for service discovery
5. **Update tests**: Modify integration tests for new API-based flow
6. **Maintain compatibility**: Ensure existing event publishing continues to work

## 📊 Current Implementation Analysis

### Current Flow (Direct MinIO)
```
SheetImageService Consumer
    ↓
1. Download PDF from MinIO (direct boto3 call)
    ↓
2. Process PDF → Generate thumbnails/previews
    ↓
3. Upload results to MinIO (direct boto3 call via StorageService)
    ↓
4. Construct public URLs manually
    ↓
5. Publish SheetPreviewGeneratedEvent
```

**Issues**:
- ❌ Bypasses FileStorageService (no metadata tracking)
- ❌ No audit trail for generated thumbnails/previews
- ❌ Manual URL construction (inconsistent with Option C)
- ❌ No integration with centralized access control
- ❌ Duplicate storage logic across services

### Target Flow (Via FileStorageService API)
```
SheetImageService Consumer
    ↓
1. Download PDF via FileStorageService GET /files/{fileId}/download
    ↓
2. Process PDF → Generate thumbnails/previews
    ↓
3. Upload results via FileStorageService POST /files/upload
    ↓  (Returns 202 Accepted for thumbnails)
    ↓
4. Receive object_key and public URL from API response
    ↓
5. Publish SheetPreviewGeneratedEvent with URLs
```

**Benefits**:
- ✅ Centralized file management and metadata
- ✅ Consistent audit trail
- ✅ Option C public/private logic automatically applied
- ✅ Proper 202 Accepted handling for async operations
- ✅ No duplicate storage code

## 🔧 Implementation Tasks

### Task 3.1: Add httpx Dependency

**File**: `requirements.txt`

```diff
# === Web Framework ===
fastapi==0.104.1
uvicorn==0.24.0
starlette==0.27.0
+httpx==0.27.0

# === Testing ===
pytest==8.4.2
```

**Rationale**: Need async HTTP client for FileStorageService API calls.

### Task 3.2: Add INTERNAL_GATEWAY_URL Configuration

**File**: `app/core/config.py`

```python
class Settings(BaseSettings):
    """Application settings loaded from environment variables."""
    
    # ... existing fields ...
    
    # FileStorageService Integration
    filestorage_service_url: str = Field(
        default="http://filestorage:5004",
        env="FILESTORAGE_SERVICE_URL",
        description="FileStorageService internal endpoint for file operations"
    )
    filestorage_timeout_seconds: int = Field(
        default=30,
        description="Timeout for FileStorageService HTTP requests"
    )
```

**Environment Variable**:
```bash
# devops/.env.local
FILESTORAGE_SERVICE_URL=http://localhost:5240  # Development
# OR
FILESTORAGE_SERVICE_URL=http://filestorage:5004  # Docker
```

### Task 3.3: Create FileStorage HTTP Client

**File**: `app/services/filestorage_client.py` (NEW)

```python
"""
HTTP client for FileStorageService API integration.

Handles file uploads and downloads via FileStorageService instead of direct MinIO.
"""

import httpx
import logging
from typing import Optional, Dict, Any
from uuid import UUID
from io import BytesIO

from app.core.config import settings


logger = logging.getLogger(__name__)


class FileStorageClientError(Exception):
    """Raised when FileStorageService API calls fail."""
    pass


class FileStorageClient:
    """Client for FileStorageService API operations."""
    
    def __init__(self):
        """Initialize HTTP client with configuration."""
        self.base_url = settings.filestorage_service_url
        self.timeout = settings.filestorage_timeout_seconds
        
        logger.info(
            f"FileStorageClient initialized: base_url={self.base_url}, "
            f"timeout={self.timeout}s"
        )
    
    async def upload_file(
        self,
        file_bytes: bytes,
        file_name: str,
        content_type: str,
        entity_type: str,
        entity_id: UUID,
        purpose: str,
        owner_id: UUID
    ) -> Dict[str, Any]:
        """
        Upload a file via FileStorageService API.
        
        Args:
            file_bytes: File content as bytes
            file_name: Original filename
            content_type: MIME type
            entity_type: Entity type ("leadsheets")
            entity_id: Entity UUID (leadsheet ID)
            purpose: File purpose ("thumbnail", "preview")
            owner_id: Owner UUID
            
        Returns:
            API response data containing:
                - file_id: UUID of stored file
                - object_key: MinIO object key
                - file_name: Original filename
                - content_type: MIME type
                - size: File size in bytes
                - uploaded_at: Upload timestamp
                - download_url: Public or presigned URL
            
        Raises:
            FileStorageClientError: If upload fails or returns non-2xx status
        """
        try:
            url = f"{self.base_url}/api/files/upload"
            
            logger.info(
                f"Uploading file to FileStorageService: name={file_name}, "
                f"type={content_type}, purpose={purpose}, size={len(file_bytes)} bytes"
            )
            
            # Prepare multipart form data
            files = {
                "file": (file_name, BytesIO(file_bytes), content_type)
            }
            
            data = {
                "entityType": entity_type,
                "entityId": str(entity_id),
                "purpose": purpose,
                "ownerId": str(owner_id)
            }
            
            # Make HTTP request with timeout
            async with httpx.AsyncClient(timeout=self.timeout) as client:
                response = await client.post(url, files=files, data=data)
            
            # Accept both 201 (Created) and 202 (Accepted) status codes
            if response.status_code not in [201, 202]:
                error_msg = (
                    f"FileStorageService upload failed: status={response.status_code}, "
                    f"body={response.text}"
                )
                logger.error(error_msg)
                raise FileStorageClientError(error_msg)
            
            response_data = response.json()
            
            logger.info(
                f"File upload {'accepted' if response.status_code == 202 else 'completed'}: "
                f"file_id={response_data.get('file_id')}, "
                f"object_key={response_data.get('object_key')}, "
                f"status={response.status_code}"
            )
            
            # Add status code to response data for consumer awareness
            response_data["status_code"] = response.status_code
            
            return response_data
            
        except httpx.TimeoutException as e:
            error_msg = f"FileStorageService upload timeout after {self.timeout}s: {e}"
            logger.error(error_msg)
            raise FileStorageClientError(error_msg)
        
        except httpx.RequestError as e:
            error_msg = f"FileStorageService upload request failed: {e}"
            logger.error(error_msg, exc_info=True)
            raise FileStorageClientError(error_msg)
        
        except Exception as e:
            error_msg = f"Unexpected error during FileStorageService upload: {e}"
            logger.error(error_msg, exc_info=True)
            raise FileStorageClientError(error_msg)
    
    async def download_file(self, object_key: str) -> bytes:
        """
        Download a file via FileStorageService API.
        
        Args:
            object_key: MinIO object key
            
        Returns:
            File content as bytes
            
        Raises:
            FileStorageClientError: If download fails
        """
        try:
            # For now, extract file_id from object_key (last segment before extension)
            # Example: leadsheets/uuid/main/file_id.pdf → file_id
            file_id = object_key.split('/')[-1].split('.')[0]
            
            url = f"{self.base_url}/api/files/{file_id}/download"
            
            logger.info(f"Downloading file from FileStorageService: object_key={object_key}")
            
            async with httpx.AsyncClient(timeout=self.timeout) as client:
                response = await client.get(url)
            
            if response.status_code != 200:
                error_msg = (
                    f"FileStorageService download failed: status={response.status_code}, "
                    f"object_key={object_key}"
                )
                logger.error(error_msg)
                raise FileStorageClientError(error_msg)
            
            file_bytes = response.content
            
            logger.info(
                f"Successfully downloaded {len(file_bytes)} bytes from {object_key}"
            )
            
            return file_bytes
            
        except httpx.TimeoutException as e:
            error_msg = f"FileStorageService download timeout after {self.timeout}s: {e}"
            logger.error(error_msg)
            raise FileStorageClientError(error_msg)
        
        except httpx.RequestError as e:
            error_msg = f"FileStorageService download request failed: {e}"
            logger.error(error_msg, exc_info=True)
            raise FileStorageClientError(error_msg)
        
        except Exception as e:
            error_msg = f"Unexpected error during FileStorageService download: {e}"
            logger.error(error_msg, exc_info=True)
            raise FileStorageClientError(error_msg)
    
    async def check_health(self) -> bool:
        """
        Check if FileStorageService is healthy.
        
        Returns:
            True if service is healthy, False otherwise
        """
        try:
            url = f"{self.base_url}/health"
            
            async with httpx.AsyncClient(timeout=5.0) as client:
                response = await client.get(url)
            
            is_healthy = response.status_code == 200
            
            if is_healthy:
                logger.debug("FileStorageService health check: OK")
            else:
                logger.warning(
                    f"FileStorageService health check failed: status={response.status_code}"
                )
            
            return is_healthy
            
        except Exception as e:
            logger.warning(f"FileStorageService health check error: {e}")
            return False
```

### Task 3.4: Update LeadsheetConsumer to Use FileStorageClient

**File**: `app/consumers/leadsheet_consumer.py`

**Changes**:

1. **Import new client**:
```python
from app.services.filestorage_client import FileStorageClient, FileStorageClientError
```

2. **Initialize client in constructor**:
```python
def __init__(self):
    """Initialize consumer with services."""
    self.connection: Optional[aio_pika.Connection] = None
    self.channel: Optional[aio_pika.Channel] = None
    self.queue: Optional[aio_pika.Queue] = None
    
    self.pdf_processor = PDFProcessor()
    self.storage = StorageService()  # Keep for backward compatibility
    self.filestorage_client = FileStorageClient()  # NEW: API client
    self.publisher = EventPublisher()
```

3. **Update `_process_leadsheet` method**:

**Replace thumbnail upload block (lines ~192-199)**:
```python
# OLD CODE (Direct MinIO):
thumbnail_object_key = await self.storage.generate_object_key(
    leadsheet_id, "thumbnail", "jpg"
)
await self.storage.upload_file(
    thumbnail_bytes, thumbnail_object_key, thumbnail_content_type
)
thumbnail_url = await self.storage.get_public_url(thumbnail_object_key)

logger.info(f"Thumbnail uploaded: {thumbnail_object_key}")
```

**NEW CODE (Via FileStorageService API)**:
```python
# Upload thumbnail via FileStorageService API
thumbnail_response = await self.filestorage_client.upload_file(
    file_bytes=thumbnail_bytes,
    file_name="thumbnail.jpg",
    content_type=thumbnail_content_type,
    entity_type="leadsheets",
    entity_id=leadsheet_id,
    purpose="thumbnail",
    owner_id=event.owner_id
)

thumbnail_object_key = thumbnail_response["object_key"]
thumbnail_url = thumbnail_response.get("download_url", thumbnail_response.get("url"))
thumbnail_file_id = UUID(thumbnail_response["file_id"])

logger.info(
    f"Thumbnail uploaded via FileStorageService: "
    f"file_id={thumbnail_file_id}, status={thumbnail_response['status_code']}"
)
```

**Replace preview pages upload block (lines ~204-215)**:
```python
# OLD CODE (Direct MinIO):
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
```

**NEW CODE (Via FileStorageService API)**:
```python
# Upload preview pages via FileStorageService API
preview_urls = {}
for idx, preview_bytes in enumerate(preview_images):
    page_num = idx + 1
    
    preview_response = await self.filestorage_client.upload_file(
        file_bytes=preview_bytes,
        file_name=f"preview_page{page_num}.png",
        content_type="image/png",
        entity_type="leadsheets",
        entity_id=leadsheet_id,
        purpose=f"preview/page{page_num}",  # Hierarchical purpose
        owner_id=event.owner_id
    )
    
    preview_url = preview_response.get("download_url", preview_response.get("url"))
    preview_urls[f"page{page_num}"] = preview_url

logger.info(
    f"Uploaded {len(preview_images)} preview pages via FileStorageService"
)
```

4. **Update result event construction (line ~221)**:
```python
# Publish success event
result_event = SheetPreviewGeneratedEvent(
    leadsheet_id=leadsheet_id,
    thumbnail_file_id=thumbnail_file_id,  # Use actual UUID from API response
    thumbnail_object_key=thumbnail_object_key,
    thumbnail_url=thumbnail_url,
    preview_urls=preview_urls,
    processed_at=datetime.utcnow(),
    processing_duration_ms=duration_ms,
    success=True,
    page_count=page_count,
    processor_version=settings.processor_version
)
```

5. **Update exception handling (line ~244)**:
```python
except (PDFProcessingError, StorageError, PublisherError, FileStorageClientError) as e:
    # Known errors - publish failure event
    logger.error(f"Processing failed for leadsheet {leadsheet_id}: {e}")
    await self._publish_failure_event(leadsheet_id, str(e), start_time)
```

### Task 3.5: Update Environment Configuration

**File**: `devops/.env.local`

Add:
```bash
# SheetImageService - FileStorageService Integration
FILESTORAGE_SERVICE_URL=http://localhost:5240
```

**File**: `devops/.env` (Docker)

Add:
```bash
# SheetImageService - FileStorageService Integration
FILESTORAGE_SERVICE_URL=http://filestorage:5004
```

### Task 3.6: Update Integration Tests

**File**: `tests/integration/test_pdf_processing_workflow.py`

**Key Changes**:

1. **Mock FileStorageService API responses**:
```python
@pytest.fixture
def mock_filestorage_upload_response():
    """Mock successful FileStorageService upload response."""
    return {
        "file_id": "f6g7h8i9-j0k1-2345-fgh2-456789012345",
        "object_key": "leadsheets/550e8400-e29b-41d4-a716-446655440000/thumbnail/f6g7h8i9-j0k1-2345-fgh2-456789012345.jpg",
        "file_name": "thumbnail.jpg",
        "content_type": "image/jpeg",
        "size": 15000,
        "uploaded_at": "2024-01-15T10:30:00Z",
        "download_url": "http://minio:9000/leadsheet-files/leadsheets/550e8400-e29b-41d4-a716-446655440000/thumbnail/f6g7h8i9-j0k1-2345-fgh2-456789012345.jpg",
        "status_code": 202  # Async upload
    }
```

2. **Test 202 Accepted handling**:
```python
@pytest.mark.asyncio
async def test_accepts_202_status_code_for_thumbnail_upload(
    mock_filestorage_upload_response
):
    """Test that consumer accepts 202 Accepted status for thumbnail uploads."""
    # Arrange
    mock_filestorage_upload_response["status_code"] = 202
    
    with patch.object(FileStorageClient, 'upload_file') as mock_upload:
        mock_upload.return_value = mock_filestorage_upload_response
        
        # Act
        consumer = LeadsheetConsumer()
        event = create_test_file_uploaded_event()
        await consumer._process_leadsheet(event)
        
        # Assert
        mock_upload.assert_called()
        assert mock_upload.call_args[1]['purpose'] == 'thumbnail'
```

3. **Test timeout handling**:
```python
@pytest.mark.asyncio
async def test_handles_filestorage_timeout_gracefully():
    """Test that consumer handles FileStorageService timeout errors."""
    with patch.object(FileStorageClient, 'upload_file') as mock_upload:
        mock_upload.side_effect = FileStorageClientError("Timeout after 30s")
        
        consumer = LeadsheetConsumer()
        event = create_test_file_uploaded_event()
        
        # Should not raise, should publish failure event
        await consumer._process_leadsheet(event)
        
        # Assert failure event was published
        # ... verify event publisher called with failure event
```

## 🔍 Verification Checklist

### Code Quality
- [ ] All imports added correctly
- [ ] No breaking changes to existing functionality
- [ ] Proper exception handling for all HTTP calls
- [ ] Logging added for all major operations
- [ ] Type hints maintained throughout

### Functionality
- [ ] Consumer accepts both 201 and 202 status codes
- [ ] Timeout handling works correctly (30s)
- [ ] FileStorageClient properly constructs multipart requests
- [ ] object_key and download_url extracted from API responses
- [ ] SheetPreviewGeneratedEvent published with correct data
- [ ] Failure events published on errors

### Configuration
- [ ] `FILESTORAGE_SERVICE_URL` added to .env.local
- [ ] `FILESTORAGE_SERVICE_URL` added to .env (Docker)
- [ ] Configuration loading works in both environments
- [ ] Timeout configuration is adjustable

### Testing
- [ ] Integration tests updated for API-based flow
- [ ] 202 Accepted handling tested
- [ ] Timeout handling tested
- [ ] Mock responses match actual API responses
- [ ] All tests pass

### Documentation
- [ ] Implementation document created
- [ ] Environment variables documented
- [ ] API integration patterns documented
- [ ] Troubleshooting guide included

## 📊 Impact Analysis

### Performance
- **Latency**: +50-100ms per file operation (HTTP overhead vs direct MinIO)
- **Throughput**: No significant impact (async processing)
- **Scalability**: Better (centralized file management)

### Security
- **Improvement**: All file operations go through centralized auth/audit
- **Consistency**: Option C public/private logic automatically applied
- **Audit Trail**: Complete metadata tracking for all generated files

### Maintainability
- **Code Duplication**: Eliminated (no duplicate storage logic)
- **Consistency**: Single source of truth for file operations
- **Testing**: Easier to mock API calls than MinIO client

## 🚀 Deployment Steps

### 1. Update Dependencies
```bash
cd src/backend/SheetImageService
pip install httpx==0.27.0
pip freeze > requirements.txt
```

### 2. Update Environment Files
```bash
# Edit devops/.env.local
echo "FILESTORAGE_SERVICE_URL=http://localhost:5240" >> devops/.env.local

# Edit devops/.env
echo "FILESTORAGE_SERVICE_URL=http://filestorage:5004" >> devops/.env
```

### 3. Run Integration Tests
```bash
cd src/backend/SheetImageService
pytest tests/integration/test_pdf_processing_workflow.py -v
```

### 4. Test Locally (Development)
```bash
# Start infrastructure
cd devops
docker-compose --profile infrastructure up -d

# Start FileStorageService
cd ../src/backend/FileStorageService
dotnet run --project FileStorageService.Api

# Start SheetImageService
cd ../SheetImageService
python -m app.main
```

### 5. Deploy to Docker
```bash
cd devops
docker-compose --profile all up --build sheetimageservice
```

### 6. Monitor Logs
```bash
# Watch SheetImageService logs
docker logs -f sheetimageservice

# Look for:
# - "FileStorageClient initialized"
# - "File upload accepted with status 202"
# - "Thumbnail uploaded via FileStorageService"
```

## 🐛 Troubleshooting

### Issue: Connection Refused
**Symptom**: `FileStorageService upload request failed: Connection refused`

**Cause**: FileStorageService not running or wrong URL

**Solution**:
```bash
# Check FileStorageService is running
curl http://localhost:5240/health

# Verify environment variable
echo $FILESTORAGE_SERVICE_URL
```

### Issue: 400 Bad Request
**Symptom**: `FileStorageService upload failed: status=400`

**Cause**: Invalid multipart form data

**Solution**: Check request format matches FileStorageService API:
```python
files = {"file": (file_name, BytesIO(file_bytes), content_type)}
data = {
    "entityType": "leadsheets",  # Must be lowercase
    "entityId": str(uuid),       # Must be string
    "purpose": "thumbnail"
}
```

### Issue: Timeout Errors
**Symptom**: `FileStorageService upload timeout after 30s`

**Cause**: Large files or slow network

**Solution**: Increase timeout in config.py:
```python
filestorage_timeout_seconds: int = Field(default=60)  # Increase to 60s
```

### Issue: 202 Status Not Handled
**Symptom**: Consumer logs warning about non-201 status

**Cause**: Old code path still checking only for 201

**Solution**: Verify status check includes both:
```python
if response.status_code not in [201, 202]:
    raise FileStorageClientError(...)
```

## 📈 Metrics and Monitoring

### Key Metrics to Track

1. **FileStorageService API Call Duration**
   - Upload: p50, p95, p99
   - Download: p50, p95, p99
   - Target: <1s for p95

2. **HTTP Status Code Distribution**
   - 201 Created count (sync uploads)
   - 202 Accepted count (async uploads)
   - 4xx/5xx error count

3. **Timeout Frequency**
   - Number of timeout errors per hour
   - Target: <1% of requests

4. **Processing Success Rate**
   - Successful thumbnail generations
   - Failed uploads (with retry count)
   - Target: >99% success rate

### Logging Best Practices

**Success Case**:
```
INFO: FileStorageClient initialized: base_url=http://filestorage:5004, timeout=30s
INFO: Uploading file to FileStorageService: name=thumbnail.jpg, type=image/jpeg, purpose=thumbnail, size=15234 bytes
INFO: File upload accepted: file_id=f6g7h8i9-..., object_key=leadsheets/.../thumbnail/..., status=202
INFO: Thumbnail uploaded via FileStorageService: file_id=f6g7h8i9-..., status=202
```

**Error Case**:
```
ERROR: FileStorageService upload failed: status=500, body={"error":"Internal server error"}
ERROR: Processing failed for leadsheet 550e8400-...: FileStorageService upload failed
INFO: Published failure event for leadsheet 550e8400-...
```

## 🔗 Related Documentation

- [Option C Implementation](PUBLIC_PRIVATE_CONTENT_IMPLEMENTATION.md)
- [FileStorageService API Reference](../reference/API-Endpoints.md)
- [Cross-Service Communication](Cross-Service-Communication.md)
- [Event-Driven Architecture](Event-Driven-Architecture.md)

## ✅ Success Criteria

Phase 3 is considered complete when:

1. ✅ **Code Changes Applied**
   - FileStorageClient implemented
   - LeadsheetConsumer updated
   - Configuration added
   - Tests updated

2. ✅ **Builds Successfully**
   - All Python imports resolve
   - No syntax errors
   - Dependencies installed

3. ✅ **Tests Pass**
   - Integration tests pass
   - 202 Accepted handling verified
   - Timeout handling tested

4. ✅ **End-to-End Works**
   - PDF upload triggers consumer
   - Thumbnails generated and uploaded
   - SheetPreviewGeneratedEvent published with correct URLs
   - URLs are public (no signing required for thumbnails)

5. ✅ **Documentation Complete**
   - This implementation guide
   - Environment variables documented
   - Troubleshooting guide complete

---

**Next Steps After Phase 3**:
- Run MinIO bucket policy setup script
- Execute database migrations (Phase 1.5 & 2.5)
- Perform end-to-end manual testing
- Update monitoring dashboards
- Deploy to staging environment
