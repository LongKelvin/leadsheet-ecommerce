namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Represents a MinIO object key with business-aligned structure validation.
/// Format: {entityType}/{entityId}/{purpose}/{fileId}.{ext}
/// </summary>
public sealed record ObjectKey
{
    public string Value { get; }

    public ObjectKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Object key cannot be null or empty.", nameof(value));

        if (!IsValidFormat(value))
            throw new ArgumentException($"Invalid object key format: {value}. Expected: entityType/entityId/purpose/fileId.ext", nameof(value));

        Value = value;
    }

    /// <summary>
    /// Creates an object key following the standard pattern.
    /// </summary>
    public static ObjectKey Create(string entityType, Guid entityId, string purpose, Guid fileId, string extension)
    {
        var key = $"{entityType.ToLowerInvariant()}/{entityId}/{purpose.ToLowerInvariant()}/{fileId}.{extension.TrimStart('.')}";
        return new ObjectKey(key);
    }

    /// <summary>
    /// Gets the entity type from the object key.
    /// </summary>
    public string GetEntityType()
    {
        var parts = Value.Split('/');
        return parts.Length > 0 ? parts[0] : string.Empty;
    }

    /// <summary>
    /// Gets the entity ID from the object key.
    /// </summary>
    public Guid GetEntityId()
    {
        var parts = Value.Split('/');
        if (parts.Length < 2 || !Guid.TryParse(parts[1], out var entityId))
            throw new InvalidOperationException($"Cannot extract entity ID from key: {Value}");
        return entityId;
    }

    /// <summary>
    /// Gets the purpose from the object key.
    /// </summary>
    public string GetPurpose()
    {
        var parts = Value.Split('/');
        return parts.Length >= 3 ? parts[2] : string.Empty;
    }

    /// <summary>
    /// Gets shard prefix for horizontal scaling (first 2 chars of entity ID).
    /// </summary>
    public string GetShardPrefix()
    {
        var entityId = GetEntityId();
        return entityId.ToString("N")[..2];
    }

    private static bool IsValidFormat(string value)
    {
        var parts = value.Split('/');
        
        // Must have at least 4 parts: entityType/entityId/purpose/filename
        // Note: purpose can be hierarchical (e.g., "preview/page1"), so we may have more parts
        if (parts.Length < 4) return false;

        // EntityType must be known
        var knownTypes = new[] { "users", "leadsheets", "products", "orders" };
        if (!knownTypes.Contains(parts[0].ToLowerInvariant())) return false;

        // EntityId must be a valid GUID (second part)
        if (!Guid.TryParse(parts[1], out _)) return false;

        // Filename must have extension (last part)
        var filename = parts[^1];
        if (!filename.Contains('.')) return false;

        return true;
    }

    public override string ToString() => Value;

    public static implicit operator string(ObjectKey objectKey) => objectKey.Value;
}
