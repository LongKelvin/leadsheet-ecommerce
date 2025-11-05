"""
Unit tests for storage service functionality
"""

import pytest
import asyncio
from unittest.mock import Mock, patch, AsyncMock
from uuid import UUID
from botocore.exceptions import ClientError
from app.services.storage_service import StorageService, StorageError


class TestStorageService:
    """Test cases for storage service."""

    @pytest.fixture
    def storage_service(self, test_settings):
        """Create storage service instance for testing."""
        with patch('boto3.client'):
            return StorageService()

    @pytest.mark.asyncio
    async def test_download_file_success(self, storage_service):
        """Test successful file download."""
        object_key = "test/file/key.pdf"
        expected_data = b"file_content_data"
        
        # Mock boto3 response
        mock_response = {
            'Body': Mock(),
            'ContentType': 'application/pdf',
            'ContentLength': len(expected_data)
        }
        mock_response['Body'].read.return_value = expected_data
        
        storage_service.client.get_object.return_value = mock_response
        
        # Execute download
        result = await storage_service.download_file(object_key)
        
        # Verify results
        assert result == expected_data
        storage_service.client.get_object.assert_called_once_with(
            Bucket=storage_service.bucket,
            Key=object_key
        )

    @pytest.mark.asyncio
    async def test_download_file_not_found(self, storage_service):
        """Test download file not found."""
        object_key = "nonexistent/file.pdf"
        
        # Mock ClientError for file not found
        error_response = {'Error': {'Code': 'NoSuchKey'}}
        storage_service.client.get_object.side_effect = ClientError(
            error_response, 'GetObject'
        )
        
        # Should raise StorageError
        with pytest.raises(StorageError) as exc_info:
            await storage_service.download_file(object_key)
        
        assert "File not found" in str(exc_info.value)
        assert object_key in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_download_file_access_denied(self, storage_service):
        """Test download with access denied."""
        object_key = "protected/file.pdf"
        
        # Mock ClientError for access denied
        error_response = {'Error': {'Code': 'AccessDenied'}}
        storage_service.client.get_object.side_effect = ClientError(
            error_response, 'GetObject'
        )
        
        # Should raise StorageError
        with pytest.raises(StorageError) as exc_info:
            await storage_service.download_file(object_key)
        
        assert "Download failed" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_upload_file_success(self, storage_service):
        """Test successful file upload."""
        file_bytes = b"test_file_content"
        object_key = "uploads/test.jpg"
        content_type = "image/jpeg"
        
        # Mock successful upload
        storage_service.client.put_object.return_value = {
            'ETag': '"abc123"',
            'ResponseMetadata': {'HTTPStatusCode': 200}
        }
        
        # Execute upload
        result = await storage_service.upload_file(file_bytes, object_key, content_type)
        
        # Verify results
        assert result == object_key
        storage_service.client.put_object.assert_called_once_with(
            Bucket=storage_service.bucket,
            Key=object_key,
            Body=file_bytes,
            ContentType=content_type
        )

    @pytest.mark.asyncio
    async def test_upload_file_error(self, storage_service):
        """Test upload file error."""
        file_bytes = b"test_content"
        object_key = "uploads/test.jpg"
        content_type = "image/jpeg"
        
        # Mock upload error
        error_response = {'Error': {'Code': 'InternalError'}}
        storage_service.client.put_object.side_effect = ClientError(
            error_response, 'PutObject'
        )
        
        # Should raise StorageError
        with pytest.raises(StorageError) as exc_info:
            await storage_service.upload_file(file_bytes, object_key, content_type)
        
        assert "Upload failed" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_generate_object_key(self, storage_service):
        """Test object key generation."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        file_type = "thumbnail"
        extension = "jpg"
        
        result = await storage_service.generate_object_key(leadsheet_id, file_type, extension)
        
        # Should follow format: leadsheets/{id}/{type}/{uuid}.{ext}
        assert result.startswith(f"leadsheets/{leadsheet_id}/{file_type}/")
        assert result.endswith(f".{extension}")
        
        # Should contain a UUID in the filename
        parts = result.split('/')
        assert len(parts) == 4  # leadsheets, id, type, filename
        filename = parts[3]
        assert len(filename.split('.')[0]) == 36  # UUID length

    @pytest.mark.asyncio
    async def test_get_public_url(self, storage_service):
        """Test public URL generation."""
        object_key = "leadsheets/123/thumbnail/file.jpg"
        
        result = await storage_service.get_public_url(object_key)
        
        # Should construct proper MinIO URL with protocol
        protocol = "https" if storage_service.secure else "http"
        expected_url = f"{protocol}://{storage_service.endpoint}/{storage_service.bucket}/{object_key}"
        assert result == expected_url

    @pytest.mark.asyncio
    async def test_check_connection_success(self, storage_service):
        """Test successful connection check."""
        # Mock successful head_bucket call
        storage_service.client.head_bucket.return_value = {
            'ResponseMetadata': {'HTTPStatusCode': 200}
        }
        
        result = await storage_service.check_connection()
        
        assert result is True
        storage_service.client.head_bucket.assert_called_once_with(
            Bucket=storage_service.bucket
        )

    @pytest.mark.asyncio
    async def test_check_connection_failure(self, storage_service):
        """Test connection check failure."""
        # Mock connection error
        error_response = {'Error': {'Code': 'NoSuchBucket'}}
        storage_service.client.head_bucket.side_effect = ClientError(
            error_response, 'HeadBucket'
        )
        
        result = await storage_service.check_connection()
        
        assert result is False

    def test_storage_service_initialization(self, test_settings):
        """Test storage service initialization with settings."""
        with patch('app.services.storage_service.settings', test_settings):
            with patch('boto3.client') as mock_boto3:
                mock_client = Mock()
                mock_boto3.return_value = mock_client
                
                storage = StorageService()
                
                # Verify boto3 client was created with correct parameters
                mock_boto3.assert_called_once()
                call_args = mock_boto3.call_args
                
                assert call_args[0][0] == 's3'
                assert call_args[1]['endpoint_url'] == test_settings.minio_url
                assert call_args[1]['aws_access_key_id'] == test_settings.minio_access_key
                assert call_args[1]['aws_secret_access_key'] == test_settings.minio_secret_key
                
                assert storage.client == mock_client
                assert storage.bucket == test_settings.minio_bucket
                assert storage.endpoint == test_settings.minio_endpoint

    @pytest.mark.asyncio
    async def test_multiple_object_key_generation_uniqueness(self, storage_service):
        """Test that multiple object key generations produce unique keys."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        file_type = "preview"
        extension = "png"
        
        # Generate multiple keys
        keys = []
        for _ in range(5):
            key = await storage_service.generate_object_key(leadsheet_id, file_type, extension)
            keys.append(key)
        
        # All keys should be unique
        assert len(set(keys)) == 5
        
        # All should follow the same pattern
        for key in keys:
            assert key.startswith(f"leadsheets/{leadsheet_id}/{file_type}/")
            assert key.endswith(f".{extension}")