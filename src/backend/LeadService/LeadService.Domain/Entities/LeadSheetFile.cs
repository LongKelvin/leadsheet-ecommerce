using LeadService.Domain.Enums;
using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// LeadSheet file entity for proper FileStorageService integration
/// Stores file references with FileId and ObjectKey for resolution to full URLs
/// Replaces Dictionary<FileType, FileReference> with proper entity relationship
/// </summary>
public class LeadSheetFile
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public FileType FileType { get; private set; }
    
    // FileStorageService integration - exactly like UserService avatar storage
    public Guid FileId { get; private set; } // Reference to FileStorageService file
    public string ObjectKey { get; private set; } = string.Empty; // MinIO path for resolution
    
    public string? OriginalFileName { get; private set; }
    public long? FileSizeBytes { get; private set; }
    public string? MimeType { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsCurrentVersion { get; private set; } = true;
    public DateTime? UploadCompletedAt { get; private set; }
    
    // Following UserService pattern for temporary file handling
    public bool IsConfirmed => UploadCompletedAt.HasValue;
    public bool IsTemporary => ObjectKey.StartsWith("temp:");
    
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheetFile() { }

    /// <summary>
    /// Create new leadsheet file reference - used when FileStorageService returns file info
    /// Similar to how UserService stores avatar FileId and ObjectKey
    /// </summary>
    public static LeadSheetFile Create(
        Guid leadSheetId, 
        FileType fileType, 
        Guid fileId, 
        string objectKey,
        string? originalFileName = null,
        long? fileSizeBytes = null,
        string? mimeType = null)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (fileId == Guid.Empty)
            throw new DomainException("FileId cannot be empty");

        if (string.IsNullOrWhiteSpace(objectKey))
            throw new DomainException("ObjectKey cannot be null or empty");

        if (fileSizeBytes.HasValue && fileSizeBytes <= 0)
            throw new DomainException("File size must be greater than zero");

        var leadSheetFile = new LeadSheetFile
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            FileType = fileType,
            FileId = fileId,
            ObjectKey = objectKey.Trim(),
            OriginalFileName = originalFileName?.Trim(),
            FileSizeBytes = fileSizeBytes,
            MimeType = mimeType?.Trim(),
            IsActive = true,
            IsCurrentVersion = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        leadSheetFile._domainEvents.Add(new LeadSheetFileUploadedEvent(
            leadSheetFile.FileId, leadSheetId, fileType.ToString(), leadSheetFile.OriginalFileName ?? "unknown", 
            leadSheetFile.MimeType ?? "application/octet-stream", leadSheetFile.Id));

        return leadSheetFile;
    }

    /// <summary>
    /// Create temporary file reference following UserService pattern
    /// Used when FileStorageService pre-signed upload URL is requested
    /// File will be confirmed later via FileUploadedIntegrationEvent
    /// </summary>
    public static LeadSheetFile CreateTemporary(
        Guid leadSheetId,
        FileType fileType,
        string objectKey,
        string? originalFileName = null)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (string.IsNullOrWhiteSpace(objectKey))
            throw new DomainException("ObjectKey cannot be null or empty");

        var tempObjectKey = objectKey.StartsWith("temp:") ? objectKey : $"temp:{objectKey}";

        var leadSheetFile = new LeadSheetFile
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            FileType = fileType,
            FileId = Guid.NewGuid(), // Generate temporary FileId to avoid EF circular dependency issues
            ObjectKey = tempObjectKey,
            OriginalFileName = originalFileName?.Trim(),
            IsActive = true,
            IsCurrentVersion = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        return leadSheetFile;
    }

    /// <summary>
    /// Mark file upload as completed - called when FileStorageService confirms successful upload
    /// </summary>
    public void MarkUploadCompleted()
    {
        if (UploadCompletedAt.HasValue)
            throw new DomainException("Upload already marked as completed");

        UploadCompletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetFileUploadCompletedEvent(FileId, LeadSheetId, FileType.ToString(), 
            OriginalFileName ?? "unknown", ObjectKey, Id));
    }

    /// <summary>
    /// Confirm temporary file upload following UserService pattern
    /// Called when FileUploadedIntegrationEvent is received from FileStorageService
    /// </summary>
    public void ConfirmUpload(Guid fileId, string confirmedObjectKey, long? fileSizeBytes = null, string? mimeType = null)
    {
        if (!IsTemporary)
            throw new DomainException("Can only confirm temporary files");

        if (fileId == Guid.Empty)
            throw new DomainException("FileId cannot be empty");

        if (string.IsNullOrWhiteSpace(confirmedObjectKey))
            throw new DomainException("Confirmed ObjectKey cannot be null or empty");

        // Update from temporary reference to confirmed file
        // FileId gets replaced with the actual FileId from FileStorageService
        FileId = fileId;
        ObjectKey = confirmedObjectKey; // Remove "temp:" prefix
        FileSizeBytes = fileSizeBytes;
        MimeType = mimeType?.Trim();
        UploadCompletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetFileUploadCompletedEvent(FileId, LeadSheetId, FileType.ToString(), 
            OriginalFileName ?? "unknown", ObjectKey, Id));
    }

    /// <summary>
    /// Replace this file with a new version (deactivate current, create new)
    /// </summary>
    public void ReplaceWith(Guid newFileId, string newObjectKey, string? newOriginalFileName = null,
        long? newFileSizeBytes = null, string? newMimeType = null)
    {
        if (!IsActive)
            throw new DomainException("Cannot replace inactive file");

        Deactivate();

        _domainEvents.Add(new LeadSheetFileReplacedEvent(
            Id, LeadSheetId, newFileId, FileType.ToString(), ObjectKey, newObjectKey, Id));
    }

    public void Deactivate()
    {
        if (!IsActive) return;

        IsActive = false;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetFileDeactivatedEvent(FileId, LeadSheetId, FileType.ToString(), 
            OriginalFileName ?? "unknown", Id));
    }

    public void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetAsCurrentVersion()
    {
        IsCurrentVersion = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetAsOldVersion()
    {
        IsCurrentVersion = false;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Update file reference when a file is replaced
    /// Updates FileId, ObjectKey, and file metadata without changing the entity structure
    /// </summary>
    public void UpdateFileReference(Guid newFileId, string newObjectKey, string newFileName, long newFileSize, string newContentType)
    {
        FileId = newFileId;
        ObjectKey = newObjectKey;
        OriginalFileName = newFileName;
        FileSizeBytes = newFileSize;
        MimeType = newContentType;
        UpdatedAt = DateTime.UtcNow;
        
        _domainEvents.Add(new LeadSheetFileUploadedEvent(FileId, LeadSheetId, FileType.ToString(), 
            OriginalFileName ?? "unknown", MimeType ?? "application/octet-stream", Guid.Empty));
    }

    // Convenience properties
    public bool IsMainPdf => FileType == FileType.MainPdf;
    public bool IsAudioPreview => FileType == FileType.AudioPreview;
    public bool IsPdfPreview => FileType == FileType.PdfPreview;
    public bool IsThumbnail => FileType == FileType.Thumbnail;
    
    public bool HasFileSize => FileSizeBytes.HasValue && FileSizeBytes > 0;
    public bool IsUploadCompleted => UploadCompletedAt.HasValue;

    /// <summary>
    /// Get file size in human-readable format
    /// </summary>
    public string GetDisplaySize()
    {
        if (!HasFileSize) return "Unknown size";

        var size = FileSizeBytes!.Value;
        string[] sizes = { "B", "KB", "MB", "GB" };
        var order = 0;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size = size / 1024;
        }

        return $"{size:0.##} {sizes[order]}";
    }

    /// <summary>
    /// Get file URL from ObjectKey - frontend will resolve this via FileStorageService
    /// Similar to how UserService resolves avatar URLs
    /// </summary>
    public string GetFileUrl(string fileStorageServiceBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(fileStorageServiceBaseUrl))
            throw new DomainException("FileStorage service base URL cannot be empty");

        return $"{fileStorageServiceBaseUrl.TrimEnd('/')}/api/files/{FileId}/download";
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}