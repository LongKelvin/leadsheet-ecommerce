using LeadService.Domain.Exceptions;

namespace LeadService.Domain.ValueObjects;

public class FileReference : IEquatable<FileReference>
{
    public Guid FileId { get; }
    public string ObjectKey { get; }
    public string? Url { get; }
    public string? ContentType { get; }
    public long? FileSize { get; }

    private FileReference(Guid fileId, string objectKey, string? url, string? contentType, long? fileSize)
    {
        FileId = fileId;
        ObjectKey = objectKey;
        Url = url;
        ContentType = contentType;
        FileSize = fileSize;
    }

    public static FileReference Create(Guid fileId, string objectKey, string? url = null, string? contentType = null, long? fileSize = null)
    {
        if (fileId == Guid.Empty)
            throw new DomainException("FileId cannot be empty");

        if (string.IsNullOrWhiteSpace(objectKey))
            throw new DomainException("ObjectKey cannot be null or empty");

        if (fileSize.HasValue && fileSize.Value <= 0)
            throw new DomainException("File size must be greater than zero");

        return new FileReference(fileId, objectKey.Trim(), url?.Trim(), contentType?.Trim(), fileSize);
    }

    public bool HasUrl => !string.IsNullOrWhiteSpace(Url);
    public bool HasContentType => !string.IsNullOrWhiteSpace(ContentType);
    public bool HasFileSize => FileSize.HasValue && FileSize > 0;

    public string GetDisplaySize()
    {
        if (!HasFileSize) return "Unknown size";

        var size = FileSize!.Value;
        string[] sizes = { "B", "KB", "MB", "GB" };
        var order = 0;
        var doubleSize = (double)size;

        while (doubleSize >= 1024 && order < sizes.Length - 1)
        {
            order++;
            doubleSize = doubleSize / 1024;
        }

        return $"{doubleSize:F2} {sizes[order]}";
    }

    public override string ToString() => 
        $"File: {FileId} ({ObjectKey})" + (HasFileSize ? $" - {GetDisplaySize()}" : "");

    public bool Equals(FileReference? other)
    {
        return other != null && FileId == other.FileId && ObjectKey == other.ObjectKey;
    }

    public override bool Equals(object? obj) => Equals(obj as FileReference);

    public override int GetHashCode() => HashCode.Combine(FileId, ObjectKey);

    public static bool operator ==(FileReference? left, FileReference? right) => 
        left?.Equals(right) ?? right is null;

    public static bool operator !=(FileReference? left, FileReference? right) => !(left == right);
}