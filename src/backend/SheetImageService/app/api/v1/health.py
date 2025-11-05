"""
Health check endpoints for API v1.

Provides health and readiness check endpoints for monitoring and orchestration.
Following Kubernetes health check patterns.
"""

from fastapi import APIRouter, status
from fastapi.responses import JSONResponse

from app.core.config import settings
from app.core.lifespan import get_consumer


router = APIRouter()


@router.get("/health")
async def health_check():
    """
    Health check endpoint.
    
    Performs deep health check of all service dependencies:
    - RabbitMQ consumer connection
    - RabbitMQ publisher connection  
    - MinIO storage connection
    
    Returns:
        Health status with details of all checks
    """
    consumer = get_consumer()
    
    is_healthy = True
    checks = {}
    
    # Check RabbitMQ consumer
    if consumer:
        consumer_healthy = (
            consumer.connection and not consumer.connection.is_closed
        )
        checks["rabbitmq_consumer"] = "healthy" if consumer_healthy else "unhealthy"
        is_healthy = is_healthy and consumer_healthy
    else:
        checks["rabbitmq_consumer"] = "not_started"
        is_healthy = False
    
    # Check RabbitMQ publisher
    if consumer and consumer.publisher:
        publisher_healthy = await consumer.publisher.health_check()
        checks["rabbitmq_publisher"] = "healthy" if publisher_healthy else "unhealthy"
        is_healthy = is_healthy and publisher_healthy
    else:
        checks["rabbitmq_publisher"] = "not_available"
        is_healthy = False
    
    # Check MinIO storage
    if consumer and consumer.publisher and consumer.publisher.storage_service:
        storage_healthy = await consumer.publisher.storage_service.health_check()
        checks["minio_storage"] = "healthy" if storage_healthy else "unhealthy"
        is_healthy = is_healthy and storage_healthy
    else:
        checks["minio_storage"] = "not_available"
        is_healthy = False
    
    return JSONResponse(
        status_code=status.HTTP_200_OK if is_healthy else status.HTTP_503_SERVICE_UNAVAILABLE,
        content={
            "status": "healthy" if is_healthy else "unhealthy",
            "service": "SheetImageService",
            "version": settings.processor_version,
            "checks": checks
        }
    )


@router.get("/ready")
async def readiness_check():
    """
    Readiness check endpoint.
    
    Kubernetes readiness probe - checks if service is ready to accept traffic.
    Less strict than health check - only validates critical path components.
    
    Returns:
        Readiness status
    """
    consumer = get_consumer()
    
    # Service is ready if consumer is started (even if connections are temporarily down)
    is_ready = consumer is not None
    
    return JSONResponse(
        status_code=status.HTTP_200_OK if is_ready else status.HTTP_503_SERVICE_UNAVAILABLE,
        content={
            "status": "ready" if is_ready else "not_ready",
            "service": "SheetImageService",
            "version": settings.processor_version
        }
    )
