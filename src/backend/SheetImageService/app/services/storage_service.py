"""
MinIO storage service for uploading and downloading files.

Provides S3-compatible object storage integration for the microservices platform.
"""

import boto3
from botocore.exceptions import ClientError, BotoCoreError
import logging
from typing import Optional
from uuid import uuid4, UUID

from app.core.config import settings


logger = logging.getLogger(__name__)


class StorageError(Exception):
    """Raised when storage operations fail."""
    pass


class StorageService:
    """Service for interacting with MinIO S3-compatible storage."""
    
    def __init__(self):
        """Initialize MinIO client with configuration from settings."""
        self.endpoint = settings.minio_endpoint
        self.access_key = settings.minio_access_key
        self.secret_key = settings.minio_secret_key
        self.bucket = settings.minio_bucket
        self.secure = settings.minio_secure
        
        # Create S3 client for MinIO
        self.client = boto3.client(
            's3',
            endpoint_url=settings.minio_url,
            aws_access_key_id=self.access_key,
            aws_secret_access_key=self.secret_key,
            config=boto3.session.Config(signature_version='s3v4'),
            region_name='us-east-1'  # MinIO doesn't care about region but boto3 requires it
        )
        
        logger.info(f"MinIO client initialized: endpoint={self.endpoint}, bucket={self.bucket}")
    
    async def download_file(self, object_key: str) -> bytes:
        """
        Download a file from MinIO.
        
        Args:
            object_key: S3 object key (path) of the file
            
        Returns:
            File content as bytes
            
        Raises:
            StorageError: If download fails
        """
        try:
            logger.info(f"Downloading file from MinIO: {object_key}")
            
            response = self.client.get_object(Bucket=self.bucket, Key=object_key)
            file_bytes = response['Body'].read()
            
            logger.info(f"Successfully downloaded {len(file_bytes)} bytes from {object_key}")
            return file_bytes
            
        except ClientError as e:
            error_code = e.response.get('Error', {}).get('Code', 'Unknown')
            if error_code == 'NoSuchKey':
                logger.error(f"File not found in MinIO: {object_key}")
                raise StorageError(f"File not found: {object_key}")
            else:
                logger.error(f"MinIO download failed for {object_key}: {e}")
                raise StorageError(f"Download failed: {e}")
        except Exception as e:
            logger.error(f"Unexpected error downloading from MinIO: {e}", exc_info=True)
            raise StorageError(f"Download failed: {e}")
    
    async def upload_file(
        self,
        file_bytes: bytes,
        object_key: str,
        content_type: str = "application/octet-stream"
    ) -> str:
        """
        Upload a file to MinIO.
        
        Args:
            file_bytes: File content as bytes
            object_key: S3 object key (path) for the file
            content_type: MIME type of the file
            
        Returns:
            The object key of the uploaded file
            
        Raises:
            StorageError: If upload fails
        """
        try:
            logger.info(f"Uploading {len(file_bytes)} bytes to MinIO: {object_key}")
            
            self.client.put_object(
                Bucket=self.bucket,
                Key=object_key,
                Body=file_bytes,
                ContentType=content_type
            )
            
            logger.info(f"Successfully uploaded file to {object_key}")
            return object_key
            
        except ClientError as e:
            logger.error(f"MinIO upload failed for {object_key}: {e}")
            raise StorageError(f"Upload failed: {e}")
        except Exception as e:
            logger.error(f"Unexpected error uploading to MinIO: {e}", exc_info=True)
            raise StorageError(f"Upload failed: {e}")
    
    async def generate_object_key(
        self,
        leadsheet_id: UUID,
        file_type: str,
        extension: str
    ) -> str:
        """
        Generate a MinIO object key following the platform's naming convention.
        
        Args:
            leadsheet_id: UUID of the leadsheet
            file_type: Type of file ("thumbnail", "preview", etc.)
            extension: File extension (e.g., "jpg", "png")
            
        Returns:
            Object key in format: leadsheets/{id}/{type}/{uuid}.{ext}
        """
        file_id = uuid4()
        object_key = f"leadsheets/{leadsheet_id}/{file_type}/{file_id}.{extension}"
        return object_key
    
    async def get_public_url(self, object_key: str) -> str:
        """
        Generate a public URL for accessing a file.
        
        Args:
            object_key: S3 object key of the file
            
        Returns:
            Public URL to access the file
        """
        # For MinIO, construct direct URL (assumes bucket is public or using presigned URLs)
        protocol = "https" if self.secure else "http"
        url = f"{protocol}://{self.endpoint}/{self.bucket}/{object_key}"
        return url
    
    async def check_connection(self) -> bool:
        """
        Check if MinIO connection is healthy.
        
        Returns:
            True if connection is healthy, False otherwise
        """
        try:
            self.client.head_bucket(Bucket=self.bucket)
            logger.debug(f"MinIO connection healthy: bucket '{self.bucket}' accessible")
            return True
        except Exception as e:
            logger.warning(f"MinIO connection check failed: {e}")
            return False
