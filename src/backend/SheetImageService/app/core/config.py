"""
Configuration management for SheetImageService.

Uses pydantic-settings for type-safe environment variable loading following
the same double-indirection pattern as .NET services where appropriate.

Loads .env from devops folder using EnvLoader pattern (same as .NET services).
"""

from pydantic_settings import BaseSettings, SettingsConfigDict
from pydantic import Field
from typing import Optional

# Import env_loader to trigger .env loading from devops folder
# This mimics the .NET Shared.Infrastructure.EnvLoader pattern
from app.core import env_loader


class Settings(BaseSettings):
    """Application settings loaded from environment variables."""
    
    model_config = SettingsConfigDict(
        # env_file removed - EnvLoader loads from devops/.env.local before Settings init
        # This ensures consistency with .NET microservices pattern
        env_file_encoding="utf-8",
        case_sensitive=False
    )
    
    # Service Configuration
    service_name: str = Field(default="SheetImageService", description="Service name for logging")
    log_level: str = Field(default="INFO", description="Logging level")
    api_port: int = Field(default=8080, description="FastAPI server port")
    
    # RabbitMQ Configuration
    rabbitmq_host: str = Field(default="localhost", description="RabbitMQ host")
    rabbitmq_port: int = Field(default=5672, description="RabbitMQ port")
    rabbitmq_user: str = Field(default="leadsheet_rabbit", description="RabbitMQ username")
    rabbitmq_password: str = Field(default="admin@123", description="RabbitMQ password")
    rabbitmq_vhost: str = Field(default="/", description="RabbitMQ virtual host")
    rabbitmq_consume_exchange: str = Field(
        default="filestorage.events",
        description="Exchange to consume FileUploadedEvent from"
    )
    filestorage_exchange: str = Field(
        default="filestorage.events",
        description="Exchange to consume FileUploadedEvent from (alias)"
    )
    sheetprocessing_exchange: str = Field(
        default="sheetprocessing.events",
        description="Exchange to publish SheetPreviewGeneratedEvent to"
    )
    rabbitmq_queue: str = Field(
        default="sheetimageservice.file.uploaded",
        description="Queue name for consuming file upload events"
    )
    queue_name: str = Field(
        default="sheetimageservice.file.uploaded",
        description="Queue name for consuming file upload events (alias)"
    )
    
    # MinIO Configuration (legacy - for direct storage access if needed)
    minio_endpoint: str = Field(default="localhost:9000", description="MinIO endpoint")
    minio_access_key: str = Field(default="minioadmin", description="MinIO access key")
    minio_secret_key: str = Field(default="minioadmin", description="MinIO secret key")
    minio_bucket: str = Field(default="leadsheet-files", description="MinIO bucket name")
    minio_secure: bool = Field(default=False, description="Use HTTPS for MinIO")
    
    # FileStorageService Integration (preferred method for file operations)
    filestorage_service_url: str = Field(
        default="http://filestorage:5004",
        env="FILESTORAGE_SERVICE_URL",
        description="FileStorageService internal endpoint for file operations"
    )
    filestorage_service_token: str = Field(
        default="dev-service-token",
        env="FILESTORAGE_SERVICE_TOKEN",
        description="Service-to-service authentication token for FileStorageService"
    )
    filestorage_timeout_seconds: int = Field(
        default=30,
        description="Timeout for FileStorageService HTTP requests in seconds"
    )
    
    # Processing Configuration
    thumbnail_width: int = Field(default=300, description="Thumbnail width in pixels")
    thumbnail_height: int = Field(default=400, description="Thumbnail height in pixels")
    preview_dpi: int = Field(default=150, description="Preview page DPI")
    max_preview_pages: int = Field(default=3, description="Maximum preview pages to generate")
    preview_pages: int = Field(default=3, description="Number of preview pages to generate")
    processor_version: str = Field(default="1.0.0", description="Processor version string")
    
    # Performance Configuration
    max_concurrent_tasks: int = Field(default=5, description="Max concurrent PDF processing tasks")
    processing_timeout_seconds: int = Field(default=120, description="Processing timeout in seconds")
    
    @property
    def rabbitmq_url(self) -> str:
        """Construct RabbitMQ connection URL."""
        return f"amqp://{self.rabbitmq_user}:{self.rabbitmq_password}@{self.rabbitmq_host}:{self.rabbitmq_port}/"
    
    @property
    def minio_url(self) -> str:
        """Construct MinIO URL."""
        protocol = "https" if self.minio_secure else "http"
        return f"{protocol}://{self.minio_endpoint}"


# Global settings instance
settings = Settings()


def get_settings() -> Settings:
    """Get application settings instance."""
    return settings
