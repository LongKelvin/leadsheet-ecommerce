namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Represents a reference to an entity that owns or is associated with a file.
/// </summary>
public sealed record EntityReference
{
    public EntityType Type { get; }
    public Guid Id { get; }

    public EntityReference(EntityType type, Guid id)
    {
        Type = type ?? throw new ArgumentNullException(nameof(type));
        Id = id;

        if (id == Guid.Empty)
            throw new ArgumentException("Entity ID cannot be empty.", nameof(id));
    }

    /// <summary>
    /// Gets the microservice boundary this entity belongs to.
    /// </summary>
    public string GetServiceBoundary()
    {
        return Type.Value switch
        {
            "users" => "UserService",
            "leadsheets" => "LeadService",
            "products" => "ProductService",
            "orders" => "OrderService",
            _ => throw new InvalidOperationException($"Unknown service boundary for entity type: {Type}")
        };
    }

    public override string ToString() => $"{Type.Value}/{Id}";
}
