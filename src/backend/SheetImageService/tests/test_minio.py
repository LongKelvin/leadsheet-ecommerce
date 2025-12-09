"""
Quick test script to verify MinIO connection and file access.
"""

import asyncio
import sys
from app.services.storage_service import StorageService
from app.core.config import settings
import logging

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)


async def test_minio_connection():
    """Test MinIO connection and list buckets."""
    
    logger.info("Testing MinIO connection...")
    logger.info(f"MinIO URL: {settings.minio_url}")
    logger.info(f"MinIO Bucket: {settings.minio_bucket}")
    
    storage = StorageService()
    
    # Test bucket access
    try:
        # List objects in bucket (limited to first 10)
        response = storage.client.list_objects_v2(
            Bucket=settings.minio_bucket,
            MaxKeys=10
        )
        
        if 'Contents' in response:
            logger.info(f"Successfully connected to MinIO bucket '{settings.minio_bucket}'")
            logger.info(f"Found {len(response['Contents'])} objects (showing first 10):")
            for obj in response['Contents'][:10]:
                logger.info(f"  - {obj['Key']} ({obj['Size']} bytes)")
        else:
            logger.info(f"Successfully connected to MinIO bucket '{settings.minio_bucket}' (empty)")
            
        return True
        
    except Exception as e:
        logger.error(f"Failed to connect to MinIO: {e}")
        return False


async def test_file_download(object_key: str):
    """Test downloading a specific file."""
    
    logger.info(f"\nTesting file download: {object_key}")
    
    storage = StorageService()
    
    try:
        file_bytes = await storage.download_file(object_key)
        logger.info(f"Successfully downloaded {len(file_bytes)} bytes")
        return True
    except Exception as e:
        logger.error(f"Download failed: {e}")
        return False


async def main():
    """Run all tests."""
    
    # Test connection
    connection_ok = await test_minio_connection()
    
    if not connection_ok:
        logger.error("\nMinIO connection failed. Please check:")
        logger.error("  1. Docker containers are running (docker ps)")
        logger.error("  2. MinIO is accessible at http://localhost:9000")
        logger.error("  3. Credentials are correct (minioadmin/minioadmin)")
        sys.exit(1)
    
    # Test file download if object key provided
    if len(sys.argv) > 1:
        object_key = sys.argv[1]
        await test_file_download(object_key)
    else:
        logger.info("\nTo test file download, run: python tests/test_minio.py <object_key>")
        logger.info("Example: python tests/test_minio.py leadsheets/abc-123/main/file.pdf")


if __name__ == "__main__":
    asyncio.run(main())
