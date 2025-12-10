using SheetImageProcessingService.Application.Features.ProcessSheetImage;
using SheetImageProcessingService.Domain.ValueObjects;

namespace SheetImageProcessingService.Application.Interfaces;

/// <summary>
/// Service for processing PDF files and generating preview images.
/// </summary>
public interface IPdfProcessorService
{
    /// <summary>
    /// Processes a PDF file and generates thumbnail and preview images.
    /// </summary>
    /// <param name="originalObjectKey">The object key of the original PDF.</param>
    /// <param name="leadSheetId">The lead sheet identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Processing result containing object keys for generated images.</returns>
    Task<ProcessSheetImageResult> ProcessPdfAsync(
        ObjectKey originalObjectKey,
        Guid leadSheetId,
        CancellationToken cancellationToken = default);
}
