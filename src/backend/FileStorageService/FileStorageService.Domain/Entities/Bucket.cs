namespace FileStorageService.Domain.Entities;

/// <summary>
/// Represents a storage bucket/container (MinIO/S3 bucket or Azure container).
/// </summary>
public sealed class Bucket(string name, string? accessPolicy = null)
{
    public string Name { get; } = name;
    public string? AccessPolicy { get; } = accessPolicy;
}
