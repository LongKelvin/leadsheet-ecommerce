"""
FastAPI application entry point for SheetImageService.

Provides health check endpoints and manages the RabbitMQ consumer lifecycle.
"""

from fastapi import FastAPI, status
from fastapi.responses import JSONResponse
from fastapi.middleware.cors import CORSMiddleware
from contextlib import asynccontextmanager
import logging
from logging.config import dictConfig
import asyncio

from app.config import settings
from app.consumers.leadsheet_consumer import LeadsheetConsumer


# Configure logging
logging_config = {
    "version": 1,
    "disable_existing_loggers": False,
    "formatters": {
        "default": {
            "format": "%(asctime)s - %(name)s - %(levelname)s - %(message)s",
        },
        "json": {
            "()": "pythonjsonlogger.jsonlogger.JsonFormatter",
            "format": "%(asctime)s %(name)s %(levelname)s %(message)s",
        },
    },
    "handlers": {
        "console": {
            "class": "logging.StreamHandler",
            "formatter": "default",
            "stream": "ext://sys.stdout",
        },
    },
    "root": {
        "level": settings.log_level,
        "handlers": ["console"],
    },
}

dictConfig(logging_config)
logger = logging.getLogger(__name__)

# Global consumer instance
consumer: LeadsheetConsumer = None


@asynccontextmanager
async def lifespan(app: FastAPI):
    """
    Manage application lifecycle - startup and shutdown.
    
    Starts RabbitMQ consumer on startup and stops it on shutdown.
    """
    global consumer
    
    # Startup
    logger.info("Starting SheetImageService...")
    logger.info(f"Configuration: {settings.model_dump(exclude={'rabbitmq_pass', 'minio_secret_key'})}")
    
    try:
        consumer = LeadsheetConsumer()
        await consumer.start()
        logger.info("Application started successfully")
    except Exception as e:
        logger.error(f"Failed to start application: {e}", exc_info=True)
        raise
    
    yield
    
    # Shutdown
    logger.info("Shutting down SheetImageService...")
    try:
        if consumer:
            await consumer.stop()
        logger.info("Application shutdown complete")
    except Exception as e:
        logger.error(f"Error during shutdown: {e}")


# Create FastAPI application
app = FastAPI(
    title="Sheet Image Service",
    description="PDF processing microservice for generating leadsheet thumbnails and previews",
    version=settings.processor_version,
    lifespan=lifespan
)

# Add CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],  # Configure appropriately for production
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)


@app.get("/", include_in_schema=False)
async def root():
    """Root endpoint - redirect to docs."""
    return JSONResponse(
        status_code=status.HTTP_200_OK,
        content={
            "service": "SheetImageService",
            "version": settings.processor_version,
            "docs": "/docs",
            "health": "/health"
        }
    )


@app.get("/health", tags=["Health"])
async def health_check():
    """
    Health check endpoint.
    
    Returns:
        Health status of the service
    """
    global consumer
    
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
        checks["rabbitmq_publisher"] = "not_started"
        is_healthy = False
    
    # Check MinIO
    if consumer and consumer.storage:
        storage_healthy = await consumer.storage.check_connection()
        checks["minio_storage"] = "healthy" if storage_healthy else "unhealthy"
        is_healthy = is_healthy and storage_healthy
    else:
        checks["minio_storage"] = "not_started"
        is_healthy = False
    
    response_status = status.HTTP_200_OK if is_healthy else status.HTTP_503_SERVICE_UNAVAILABLE
    
    return JSONResponse(
        status_code=response_status,
        content={
            "status": "healthy" if is_healthy else "unhealthy",
            "service": "SheetImageService",
            "version": settings.processor_version,
            "checks": checks
        }
    )


@app.get("/ready", tags=["Health"])
async def readiness_check():
    """
    Readiness check endpoint for Kubernetes.
    
    Returns:
        Readiness status of the service
    """
    global consumer
    
    # Service is ready if consumer is created and connected
    is_ready = (
        consumer is not None and 
        consumer.connection and 
        not consumer.connection.is_closed
    )
    
    response_status = status.HTTP_200_OK if is_ready else status.HTTP_503_SERVICE_UNAVAILABLE
    
    return JSONResponse(
        status_code=response_status,
        content={
            "status": "ready" if is_ready else "not_ready",
            "service": "SheetImageService"
        }
    )


@app.get("/metrics", tags=["Monitoring"])
async def metrics():
    """
    Metrics endpoint for monitoring.
    
    Returns:
        Basic service metrics
    """
    # TODO: Implement proper metrics with Prometheus client
    return JSONResponse(
        content={
            "service": "SheetImageService",
            "version": settings.processor_version,
            "uptime": "available_via_process_monitoring"
        }
    )


if __name__ == "__main__":
    import uvicorn
    
    uvicorn.run(
        "app.main:app",
        host="0.0.0.0",
        port=settings.api_port,
        log_level=settings.log_level.lower(),
        reload=True  # Enable auto-reload for development
    )
