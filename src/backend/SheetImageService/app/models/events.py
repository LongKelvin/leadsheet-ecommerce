"""
Event models for RabbitMQ integration.

These schemas match the C# event definitions in FileStorageService and LeadService
for seamless cross-language event-driven communication.
"""

from pydantic import BaseModel, Field
from datetime import datetime
from typing import Optional, Dict
from uuid import UUID, uuid4


class FileUploadedIntegrationEvent(BaseModel):
    """
    Event published by FileStorageService when a file is uploaded.
    
    Consumed by SheetImageService to trigger PDF processing.
    Must match C# schema in FileStorageService.Application.Events.
    """
    
    # Base event properties (camelCase aliases for C# compatibility)
    event_id: UUID = Field(default_factory=uuid4, alias="eventId")
    occurred_at: datetime = Field(default_factory=datetime.utcnow, alias="occurredAt")
    event_type: str = Field(default="FileUploadedIntegrationEvent", alias="eventType")
    
    # File properties
    file_id: UUID = Field(default_factory=uuid4, alias="fileId")
    object_key: str = Field(default="", alias="objectKey")
    file_name: str = Field(default="", alias="fileName")
    content_type: str = Field(default="", alias="contentType")
    file_size: int = Field(default=0, alias="fileSize")
    
    # Ownership and context
    owner_id: UUID = Field(default_factory=uuid4, alias="ownerId")
    uploaded_at: datetime = Field(default_factory=datetime.utcnow, alias="uploadedAt")
    
    # Business context
    purpose: str = ""  # "main", "audio", "thumbnail", etc.
    entity_type: str = Field(default="", alias="entityType")
    entity_id: UUID = Field(default_factory=uuid4, alias="entityId")
    
    # Storage metadata
    storage_provider: str = Field(default="MinIO", alias="storageProvider")
    
    model_config = {
        "populate_by_name": True,  # Allow both camelCase and snake_case
        "json_encoders": {
            UUID: str,
            datetime: lambda v: v.isoformat()
        }
    }
    
    def should_process(self) -> bool:
        """
        Determine if this event should trigger processing.
        
        Only process leadsheet main files.
        """
        return (
            self.entity_type.lower() == "leadsheets" and
            self.purpose.lower() == "main" and
            self.content_type == "application/pdf"
        )


class SheetPreviewGeneratedEvent(BaseModel):
    """
    Event published by SheetImageService when processing completes.
    
    Consumed by LeadService to update leadsheet with thumbnail/preview URLs.
    Must match C# schema in LeadService.Application.Events.
    """
    
    # Base event properties (camelCase aliases for C# compatibility)
    event_id: UUID = Field(default_factory=uuid4, alias="eventId")
    occurred_at: datetime = Field(default_factory=datetime.utcnow, alias="occurredAt")
    event_type: str = Field(default="SheetPreviewGeneratedEvent", alias="eventType")
    
    # Leadsheet reference
    leadsheet_id: UUID = Field(default_factory=uuid4, alias="leadsheetId")
    
    # Thumbnail results
    thumbnail_file_id: Optional[UUID] = Field(default=None, alias="thumbnailFileId")
    thumbnail_object_key: Optional[str] = Field(default=None, alias="thumbnailObjectKey")
    thumbnail_url: Optional[str] = Field(default=None, alias="thumbnailUrl")
    
    # Watermarked preview (optional - for future implementation)
    watermarked_file_id: Optional[UUID] = Field(default=None, alias="watermarkedFileId")
    watermarked_object_key: Optional[str] = Field(default=None, alias="watermarkedObjectKey")
    
    # Preview page URLs (page_1, page_2, etc.)
    preview_urls: Dict[str, str] = Field(default_factory=dict, alias="previewUrls")
    
    # Processing metadata
    processed_at: datetime = Field(default_factory=datetime.utcnow, alias="processedAt")
    processing_duration_ms: int = Field(default=0, alias="processingDurationMs")
    success: bool = True
    error_message: Optional[str] = Field(default=None, alias="errorMessage")
    page_count: int = Field(default=0, alias="pageCount")
    processor_version: str = Field(default="1.0.0", alias="processorVersion")
    
    model_config = {
        "populate_by_name": True,  # Allow both camelCase and snake_case
        "json_encoders": {
            UUID: str,
            datetime: lambda v: v.isoformat()
        }
    }
