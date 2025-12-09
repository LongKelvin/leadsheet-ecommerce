"""
Logging configuration for SheetImageService.

Provides centralized logging setup using Python's logging module
with structured JSON logging support and file rotation.
"""

import logging
import os
from pathlib import Path
from logging.config import dictConfig
from app.core.config import settings


def configure_logging():
    """
    Configure application-wide logging.
    
    Sets up both console and file logging with rotation.
    File logs are stored in logs/ directory relative to the project root.
    """
    # Ensure logs directory exists
    log_dir = Path(__file__).parent.parent.parent / "logs"
    log_dir.mkdir(exist_ok=True)
    
    log_file = log_dir / "sheetimageservice.log"
    error_log_file = log_dir / "sheetimageservice_errors.log"
    
    logging_config = {
        "version": 1,
        "disable_existing_loggers": False,
        "formatters": {
            "default": {
                "format": "%(asctime)s - %(name)s - %(levelname)s - %(message)s",
            },
            "detailed": {
                "format": "%(asctime)s - %(name)s - %(levelname)s - [%(filename)s:%(lineno)d] - %(message)s",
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
            "file": {
                "class": "logging.handlers.RotatingFileHandler",
                "formatter": "detailed",
                "filename": str(log_file),
                "maxBytes": 10485760,  # 10MB
                "backupCount": 5,
                "encoding": "utf-8",
            },
            "error_file": {
                "class": "logging.handlers.RotatingFileHandler",
                "formatter": "detailed",
                "filename": str(error_log_file),
                "maxBytes": 10485760,  # 10MB
                "backupCount": 5,
                "encoding": "utf-8",
                "level": "ERROR",
            },
        },
        "root": {
            "level": settings.log_level.upper(),  # Normalize to uppercase (DEBUG, INFO, etc.)
            "handlers": ["console", "file", "error_file"],
        },
        "loggers": {
            "uvicorn": {
                "level": "INFO",
                "handlers": ["console", "file"],
                "propagate": False,
            },
            "uvicorn.access": {
                "level": "INFO",
                "handlers": ["console", "file"],
                "propagate": False,
            },
            "uvicorn.error": {
                "level": "ERROR",
                "handlers": ["console", "file", "error_file"],
                "propagate": False,
            },
        },
    }
    
    dictConfig(logging_config)
    
    # Log initialization message
    logger = logging.getLogger(__name__)
    logger.info(f"Logging configured - Log files: {log_file}, {error_log_file}")
    logger.info(f"Log level: {settings.log_level.upper()}")
    
    return logger


# Configure logging on module import
logger = configure_logging()
