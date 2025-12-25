namespace SheetImageProcessingService.Domain.ValueObjects;

/// <summary>
/// Represents an object key (path) in cloud storage.
/// </summary>
public sealed record ObjectKey
{
    /// <summary>
    /// Gets the object key value.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectKey"/> class.
    /// </summary>
    /// <param name="value">The object key value.</param>
    /// <exception cref="ArgumentException">Thrown when value is null or whitespace.</exception>
    public ObjectKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Object key cannot be null or whitespace.", nameof(value));

        Value = value;
    }

    /// <summary>
    /// Implicitly converts a string to an ObjectKey.
    /// </summary>
    public static implicit operator string(ObjectKey objectKey) => objectKey.Value;

    /// <summary>
    /// Implicitly converts an ObjectKey to a string.
    /// </summary>
    public static implicit operator ObjectKey(string value) => new(value);

    public override string ToString() => Value;
}
