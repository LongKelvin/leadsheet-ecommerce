namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Represents a file's storage path with validation.
/// </summary>
public sealed record FilePath
{
    public string Value { get; }
    public FilePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.Contains("/"))
            throw new ArgumentException("Invalid file path format.", nameof(value));
        Value = value;
    }
    public override string ToString() => Value;
}
