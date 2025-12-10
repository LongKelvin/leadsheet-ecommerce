using MediatR;

namespace SheetImageProcessingService.Application.Features.ProcessSheetImage;

/// <summary>
/// Command to process a lead sheet PDF and generate preview images.
/// </summary>
public sealed record ProcessSheetImageCommand : IRequest<ProcessSheetImageResult>
{
    /// <summary>
    /// Gets the lead sheet identifier.
    /// </summary>
    public Guid LeadSheetId { get; init; }

    /// <summary>
    /// Gets the object key of the original PDF file in storage.
    /// </summary>
    public string OriginalObjectKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets the retry attempt number (starts at 0).
    /// </summary>
    public int RetryAttempt { get; init; }
}
