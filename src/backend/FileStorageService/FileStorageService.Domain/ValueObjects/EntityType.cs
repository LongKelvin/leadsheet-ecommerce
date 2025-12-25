namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Represents the type of entity that owns or references a file.
/// Aligns with microservice boundaries.
/// </summary>
public sealed record EntityType
{
    public string Value { get; }

    public EntityType(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Entity type cannot be null or empty.", nameof(value));

        if (!IsKnownType(value))
            throw new ArgumentException($"Unknown entity type: {value}", nameof(value));

        Value = value.ToLowerInvariant();
    }

    // Known entity types aligned with microservice boundaries
    public static readonly EntityType Users = new("users");
    public static readonly EntityType Leadsheets = new("leadsheets");
    public static readonly EntityType Products = new("products");
    public static readonly EntityType Orders = new("orders");

    public static readonly IReadOnlyList<EntityType> KnownTypes = new[]
    {
        Users, Leadsheets, Products, Orders
    };

    public static bool IsKnownType(string value)
    {
        return KnownTypes.Any(t => t.Value.Equals(value?.ToLowerInvariant()));
    }

    public override string ToString() => Value;

    public static implicit operator string(EntityType entityType) => entityType.Value;
}
