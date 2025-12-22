using System.Text.RegularExpressions;

namespace PaymentService.Domain.ValueObjects;

/// <summary>
/// Value object representing an idempotency key for duplicate request prevention.
/// Ensures requests with the same key are processed only once.
/// </summary>
public sealed partial record IdempotencyKey
{
    private const int MaxLength = 255;
    private static readonly Regex ValidationPattern = GetValidationPattern();

    /// <summary>
    /// The idempotency key value.
    /// </summary>
    public string Value { get; init; }

    private IdempotencyKey(string value)
    {
        Value = value;
    }

    /// <summary>
    /// Creates a new IdempotencyKey from a string value.
    /// </summary>
    /// <param name="value">The idempotency key string.</param>
    /// <returns>A new IdempotencyKey instance.</returns>
    /// <exception cref="ArgumentException">Thrown when the value is invalid.</exception>
    public static IdempotencyKey Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Idempotency key cannot be null or empty.", nameof(value));

        if (value.Length > MaxLength)
            throw new ArgumentException($"Idempotency key cannot exceed {MaxLength} characters.", nameof(value));

        if (!ValidationPattern.IsMatch(value))
            throw new ArgumentException(
                "Idempotency key must contain only alphanumeric characters, hyphens, and underscores.",
                nameof(value));

        return new IdempotencyKey(value);
    }

    /// <summary>
    /// Attempts to create an IdempotencyKey from a string value.
    /// </summary>
    /// <param name="value">The idempotency key string.</param>
    /// <param name="idempotencyKey">The created IdempotencyKey if successful.</param>
    /// <returns>True if the key was created successfully; otherwise false.</returns>
    public static bool TryCreate(string? value, out IdempotencyKey? idempotencyKey)
    {
        idempotencyKey = null;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            idempotencyKey = Create(value);
            return true;
        }
        catch
        {
            return false;
        }
    }

    [GeneratedRegex(@"^[a-zA-Z0-9_-]+$")]
    private static partial Regex GetValidationPattern();

    public override string ToString() => Value;

    public static implicit operator string(IdempotencyKey key) => key.Value;
}
