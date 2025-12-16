"""
HTTP client for FileStorageService API integration.

Handles file uploads and downloads via FileStorageService instead of direct MinIO.
Supports both synchronous (201 Created) and asynchronous (202 Accepted) responses.
"""

import httpx
import logging
from typing import Dict, Any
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
            purpose: File purpose ("thumbnail", "preview/page1", etc.)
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
                - status_code: HTTP status (201 or 202)
            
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
            
            # Prepare headers with service token for authentication
            headers = {
                "Authorization": f"Bearer {settings.filestorage_service_token}"
            }
            
            # Make HTTP request with timeout
            async with httpx.AsyncClient(timeout=self.timeout) as client:
                response = await client.post(url, files=files, data=data, headers=headers)
            
            # Accept both 201 (Created) and 202 (Accepted) status codes
            # 201: Synchronous upload completed
            # 202: Asynchronous upload accepted (processing in background)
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
        
        Note: Currently extracts file_id from object_key for API call.
        Future enhancement: Store file_id in event for direct lookup.
        
        Args:
            object_key: MinIO object key (e.g., "leadsheets/{id}/main/{file_id}.pdf")
            
        Returns:
            File content as bytes
            
        Raises:
            FileStorageClientError: If download fails
        """
        try:
            # Extract file_id from object_key (last segment before extension)
            # Example: leadsheets/uuid/main/file_id.pdf → file_id
            file_id = object_key.split('/')[-1].split('.')[0]
            
            url = f"{self.base_url}/api/files/{file_id}/download"
            
            logger.info(f"Downloading file from FileStorageService: object_key={object_key}")
            
            # Prepare headers with service token for authentication
            headers = {
                "Authorization": f"Bearer {settings.filestorage_service_token}"
            }
            
            async with httpx.AsyncClient(timeout=self.timeout) as client:
                response = await client.get(url, headers=headers)
            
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
