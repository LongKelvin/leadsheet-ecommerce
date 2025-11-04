"""
Event models for RabbitMQ integration.

These schemas match the C# event definitions in FileStorageService and LeadService
for seamless cross-language event-driven communication.
"""

from dataclasses import dataclass, field
from datetime import datetime
from typing import Optional, Dict
from uuid import UUID, uuid4


@dataclass
class FileUploadedIntegrationEvent:
    """
    Event published by FileStorageService when a file is uploaded.
    
    Consumed by SheetImageService to trigger PDF processing.
    Must match C# schema in FileStorageService.Application.Events.
    """
    
    # Base event properties
    event_id: UUID = field(default_factory=uuid4)
    occurred_at: datetime = field(default_factory=datetime.utcnow)
    event_type: str = "FileUploadedIntegrationEvent"
    
    # File properties
    file_id: UUID = field(default_factory=uuid4)
    object_key: str = ""
    file_name: str = ""
    content_type: str = ""
    file_size: int = 0
    
    # Ownership and context
    owner_id: UUID = field(default_factory=uuid4)
    uploaded_at: datetime = field(default_factory=datetime.utcnow)
    
    # Business context
    purpose: str = ""  # "main", "audio", "thumbnail", etc.
    entity_type: str = ""  # "leadsheets", "user", etc.
    entity_id: UUID = field(default_factory=uuid4)
    
    # Storage metadata
    storage_provider: str = "MinIO"
    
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
    
    @classmethod
    def from_dict(cls, data: dict) -> "FileUploadedIntegrationEvent":
        """Create event from dictionary (JSON deserialization)."""
        return cls(
            event_id=UUID(data.get("eventId", data.get("event_id", str(uuid4())))),
            occurred_at=datetime.fromisoformat(data.get("occurredAt", data.get("occurred_at", datetime.utcnow().isoformat())).replace("Z", "+00:00")),
            event_type=data.get("eventType", data.get("event_type", "FileUploadedIntegrationEvent")),
            file_id=UUID(data.get("fileId", data.get("file_id"))),
            object_key=data.get("objectKey", data.get("object_key")),
            file_name=data.get("fileName", data.get("file_name")),
            content_type=data.get("contentType", data.get("content_type")),
            file_size=data.get("fileSize", data.get("file_size")),
            owner_id=UUID(data.get("ownerId", data.get("owner_id"))),
            uploaded_at=datetime.fromisoformat(data.get("uploadedAt", data.get("uploaded_at", datetime.utcnow().isoformat())).replace("Z", "+00:00")),
            purpose=data.get("purpose", ""),
            entity_type=data.get("entityType", data.get("entity_type")),
            entity_id=UUID(data.get("entityId", data.get("entity_id"))),
            storage_provider=data.get("storageProvider", data.get("storage_provider", "MinIO"))
        )


@dataclass
class SheetPreviewGeneratedEvent:
    """
    Event published by SheetImageService when processing completes.
    
    Consumed by LeadService to update leadsheet with thumbnail/preview URLs.
    Must match C# schema in LeadService.Application.Events.
    """
    
    # Base event properties
    event_id: UUID = field(default_factory=uuid4)
    occurred_at: datetime = field(default_factory=datetime.utcnow)
    event_type: str = "SheetPreviewGeneratedEvent"
    
    # Leadsheet reference
    leadsheet_id: UUID = field(default_factory=uuid4)
    
    # Thumbnail results
    thumbnail_file_id: Optional[UUID] = None
    thumbnail_object_key: Optional[str] = None
    thumbnail_url: Optional[str] = None
    
    # Watermarked preview (optional - for future implementation)
    watermarked_file_id: Optional[UUID] = None
    watermarked_object_key: Optional[str] = None
    
    # Preview page URLs (page_1, page_2, etc.)
    preview_urls: Dict[str, str] = field(default_factory=dict)
    
    # Processing metadata
    processed_at: datetime = field(default_factory=datetime.utcnow)
    processing_duration_ms: int = 0
    success: bool = True
    error_message: Optional[str] = None
    page_count: int = 0
    processor_version: str = "1.0.0"
    
    def to_dict(self) -> dict:
        """Convert to dictionary for JSON serialization (camelCase for C# compatibility)."""
        return {
            "eventId": str(self.event_id),
            "occurredAt": self.occurred_at.isoformat() + "Z",
            "eventType": self.event_type,
            "leadsheetId": str(self.leadsheet_id),
            "thumbnailFileId": str(self.thumbnail_file_id) if self.thumbnail_file_id else None,
            "thumbnailObjectKey": self.thumbnail_object_key,
            "thumbnailUrl": self.thumbnail_url,
            "watermarkedFileId": str(self.watermarked_file_id) if self.watermarked_file_id else None,
            "watermarkedObjectKey": self.watermarked_object_key,
            "previewUrls": self.preview_urls,
            "processedAt": self.processed_at.isoformat() + "Z",
            "processingDurationMs": self.processing_duration_ms,
            "success": self.success,
            "errorMessage": self.error_message,
            "pageCount": self.page_count,
            "processorVersion": self.processor_version
        }
