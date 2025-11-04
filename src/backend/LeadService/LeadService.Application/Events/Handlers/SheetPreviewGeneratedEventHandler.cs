using Microsoft.Extensions.Logging;

using LeadService.Application.Events;
using LeadService.Domain.Interfaces;

namespace LeadService.Application.Events.Handlers;

/// <summary>
/// Handles SheetPreviewGeneratedEvent from Python SheetImageService.
/// Updates LeadSheet entity with thumbnail information and preview URLs after image processing completes.
/// </summary>
public class SheetPreviewGeneratedEventHandler
{
    private readonly ILeadSheetRepository _leadSheetRepository;
    private readonly ILogger<SheetPreviewGeneratedEventHandler> _logger;

    public SheetPreviewGeneratedEventHandler(
        ILeadSheetRepository leadSheetRepository,
        ILogger<SheetPreviewGeneratedEventHandler> logger)
    {
        _leadSheetRepository = leadSheetRepository;
        _logger = logger;
    }

    public async Task HandleAsync(SheetPreviewGeneratedEvent eventData, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing SheetPreviewGeneratedEvent: LeadsheetId={LeadsheetId}, Success={Success}, ProcessingDuration={ProcessingDurationMs}ms, PageCount={PageCount}",
                eventData.LeadsheetId, eventData.Success, eventData.ProcessingDurationMs, eventData.PageCount);

            // Check if processing was successful
            if (!eventData.Success)
            {
                _logger.LogWarning("Sheet preview generation failed for leadsheet {LeadsheetId}. Error: {ErrorMessage}",
                    eventData.LeadsheetId, eventData.ErrorMessage);
                return;
            }

            // Retrieve leadsheet entity
            var leadSheet = await _leadSheetRepository.GetByIdAsync(eventData.LeadsheetId, cancellationToken);

            if (leadSheet == null)
            {
                _logger.LogWarning("LeadSheet not found: {LeadsheetId}. Event will be acknowledged but not processed.",
                    eventData.LeadsheetId);
                return;
            }

            // Update thumbnail if provided
            if (eventData.ThumbnailFileId.HasValue && !string.IsNullOrEmpty(eventData.ThumbnailObjectKey))
            {
                _logger.LogDebug("Updating thumbnail for leadsheet {LeadsheetId}: FileId={ThumbnailFileId}, ObjectKey={ThumbnailObjectKey}",
                    eventData.LeadsheetId, eventData.ThumbnailFileId.Value, eventData.ThumbnailObjectKey);

                leadSheet.UpdateThumbnail(
                    eventData.ThumbnailFileId.Value,
                    eventData.ThumbnailObjectKey,
                    eventData.ThumbnailUrl);

                _logger.LogInformation("Thumbnail updated for leadsheet {LeadsheetId}: {ThumbnailUrl}",
                    eventData.LeadsheetId, eventData.ThumbnailUrl ?? "(no URL)");
            }

            // Add preview URLs for all pages
            if (eventData.PreviewUrls != null && eventData.PreviewUrls.Count > 0)
            {
                _logger.LogDebug("Adding {PreviewUrlCount} preview URLs for leadsheet {LeadsheetId}",
                    eventData.PreviewUrls.Count, eventData.LeadsheetId);

                foreach (var previewUrl in eventData.PreviewUrls)
                {
                    leadSheet.AddPreviewUrl(previewUrl.Key, previewUrl.Value);
                }

                _logger.LogInformation("Added {PreviewUrlCount} preview URLs for leadsheet {LeadsheetId}",
                    eventData.PreviewUrls.Count, eventData.LeadsheetId);
            }

            // Persist changes to database
            await _leadSheetRepository.UpdateAsync(leadSheet, cancellationToken);

            _logger.LogInformation("Successfully processed sheet preview for leadsheet {LeadsheetId}. Thumbnail: {HasThumbnail}, PreviewUrls: {PreviewUrlCount}, ProcessingTime: {ProcessingDurationMs}ms, Processor: {ProcessorVersion}",
                eventData.LeadsheetId,
                eventData.ThumbnailFileId.HasValue,
                eventData.PreviewUrls?.Count ?? 0,
                eventData.ProcessingDurationMs,
                eventData.ProcessorVersion);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}",
                eventData.LeadsheetId);
            throw; // Rethrow for infrastructure-level error handling (requeue)
        }
    }
}
