"""
Logging configuration for SheetImageService.

Provides centralized logging setup using Python's logging module
with structured JSON logging support.
"""

import logging
from logging.config import dictConfig
from app.core.config import settings


def configure_logging():
    """
    Configure application-wide logging.
    
    Sets up console logging with configurable format (default or JSON)
    based on application settings.
    """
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
            "level": settings.log_level.upper(),  # Normalize to uppercase (DEBUG, INFO, etc.)
            "handlers": ["console"],
        },
    }
    
    dictConfig(logging_config)
    
    # Return logger for convenience
    return logging.getLogger(__name__)


# Configure logging on module import
logger = configure_logging()
