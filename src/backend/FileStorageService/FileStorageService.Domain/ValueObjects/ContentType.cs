namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Encapsulates MIME type with validation for supported types.
/// </summary>
public sealed record ContentType
{
    public string Value { get; }
    private static readonly HashSet<string> SupportedTypes = new(["image/png", "image/jpeg", "audio/mpeg", "audio/wav", "application/pdf"]);
    public ContentType(string value)
    {
        if (!SupportedTypes.Contains(value))
            throw new ArgumentException($"Unsupported content type: {value}", nameof(value));
        Value = value;
    }
    public override string ToString() => Value;
}
