namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Represents file size with max size constraints.
/// </summary>
public sealed record FileSize
{
    public long Value { get; }
    public FileSize(long value, string extension)
    {
        long max = extension.ToLowerInvariant() switch
        {
            ".pdf" => 50 * 1024 * 1024,
            ".png" or ".jpeg" or ".jpg" => 10 * 1024 * 1024,
            ".mp3" or ".wav" => 100 * 1024 * 1024,
            _ => throw new ArgumentException($"Unsupported file extension: {extension}", nameof(extension))
        };
        if (value > max)
            throw new ArgumentException($"File size exceeds limit for {extension}", nameof(value));
        Value = value;
    }
    public override string ToString() => Value.ToString();
}
