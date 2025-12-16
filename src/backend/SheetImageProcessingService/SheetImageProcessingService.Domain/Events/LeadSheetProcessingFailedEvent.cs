namespace SheetImageProcessingService.Domain.Events;

/// <summary>
/// Domain event raised when lead sheet processing fails.
/// </summary>
public sealed record LeadSheetProcessingFailedEvent
{
    /// <summary>
    /// Gets the lead sheet identifier.
    /// </summary>
    public Guid LeadSheetId { get; init; }

    /// <summary>
    /// Gets the original object key that failed processing.
    /// </summary>
    public string OriginalObjectKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets the error message describing the failure.
    /// </summary>
    public string ErrorMessage { get; init; } = string.Empty;

    /// <summary>
    /// Gets the exception type that caused the failure.
    /// </summary>
    public string? ExceptionType { get; init; }

    /// <summary>
    /// Gets the timestamp when the failure occurred.
    /// </summary>
    public DateTime FailedAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Gets the retry attempt number.
    /// </summary>
    public int RetryAttempt { get; init; }
}
