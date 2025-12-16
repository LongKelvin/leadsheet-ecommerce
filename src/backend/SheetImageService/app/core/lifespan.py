"""
Application lifecycle management for SheetImageService.

Manages startup and shutdown procedures including RabbitMQ consumer
initialization and cleanup.
"""

from contextlib import asynccontextmanager
from fastapi import FastAPI
import logging

from app.core.config import settings
from app.consumers.leadsheet_consumer import LeadsheetConsumer


logger = logging.getLogger(__name__)

# Global consumer instance
consumer: LeadsheetConsumer = None


@asynccontextmanager
async def lifespan(app: FastAPI):
    """
    Manage application lifecycle - startup and shutdown.
    
    Starts RabbitMQ consumer on startup and stops it on shutdown.
    
    Args:
        app: FastAPI application instance
        
    Yields:
        Control to the application during its lifetime
    """
    global consumer
    
    # Startup
    logger.info("Starting SheetImageService...")
    logger.info(f"Configuration: {settings.model_dump(exclude={'rabbitmq_password', 'minio_secret_key'})}")
    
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


def get_consumer() -> LeadsheetConsumer:
    """
    Get the global consumer instance.
    
    Returns:
        The active LeadsheetConsumer instance or None if not started
    """
    return consumer
