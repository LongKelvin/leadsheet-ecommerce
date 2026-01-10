using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using LeadService.Application.Common;
using LeadService.Application.Events;
using LeadService.Domain.Interfaces;

namespace LeadService.Application.Events.Handlers;

/// <summary>
/// Handles SheetPreviewGeneratedEvent from SheetImageProcessingService.
/// Updates LeadSheet entity with thumbnail and preview URLs after image processing completes.
/// Constructs full public URLs from MinIO object keys for zero-latency frontend access.
/// </summary>
public class SheetPreviewGeneratedEventHandler
{
    private readonly ILeadSheetRepository _leadSheetRepository;
    private readonly StorageOptions _storageOptions;
    private readonly ILogger<SheetPreviewGeneratedEventHandler> _logger;

    public SheetPreviewGeneratedEventHandler(
        ILeadSheetRepository leadSheetRepository,
        IOptions<StorageOptions> storageOptions,
        ILogger<SheetPreviewGeneratedEventHandler> logger)
    {
        _leadSheetRepository = leadSheetRepository;
        _storageOptions = storageOptions.Value;
        _logger = logger;
    }

    public async Task HandleAsync(SheetPreviewGeneratedEvent eventData, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Processing SheetPreviewGeneratedEvent: LeadSheetId={LeadSheetId}, ThumbnailKey={ThumbnailKey}, PreviewCount={PreviewCount}, TotalPages={TotalPages}, GeneratedAt={GeneratedAt}",
                eventData.LeadSheetId, eventData.ThumbnailKey, eventData.PreviewKeys.Count, eventData.TotalPages, eventData.GeneratedAt);

            // Retrieve leadsheet entity
            var leadSheet = await _leadSheetRepository.GetByIdAsync(eventData.LeadSheetId, cancellationToken);

            if (leadSheet == null)
            {
                _logger.LogWarning("LeadSheet not found: {LeadSheetId}. Event will be acknowledged but not processed.",
                    eventData.LeadSheetId);
                return;
            }

            // Get MinIO configuration from Options
            var publicEndpoint = _storageOptions.PublicEndpoint;
            var bucketName = _storageOptions.BucketName;

            _logger.LogDebug("MinIO Configuration: Endpoint={Endpoint}, Bucket={Bucket}",
                publicEndpoint, bucketName);

            // Update thumbnail if provided
            if (!string.IsNullOrEmpty(eventData.ThumbnailKey))
            {
                // Generate a placeholder FileId since SheetImageProcessingService doesn't track FileStorage FileIds
                // The object key is the source of truth for locating files
                var thumbnailFileId = Guid.NewGuid();

                _logger.LogDebug(
                    "Updating thumbnail for leadsheet {LeadSheetId}: ObjectKey={ThumbnailKey}",
                    eventData.LeadSheetId, eventData.ThumbnailKey);

                // Store ObjectKey only - URL will be generated dynamically during mapping
                leadSheet.UpdateThumbnail(
                    thumbnailFileId,
                    eventData.ThumbnailKey);

                _logger.LogInformation("Thumbnail ObjectKey updated for leadsheet {LeadSheetId}: {ThumbnailKey}",
                    eventData.LeadSheetId, eventData.ThumbnailKey);
            }

            // Preview URLs are now generated dynamically during mapping - no need to store them
            // Clear any existing preview URLs (they shouldn't exist but just in case)
            leadSheet.ClearPreviewUrls();

            // Log preview keys for debugging but don't store URLs
            if (eventData.PreviewKeys.Count > 0)
            {
                _logger.LogInformation(
                    "Preview generation completed for leadsheet {LeadSheetId}: {PreviewCount} preview pages generated (URLs will be generated dynamically)",
                    eventData.LeadSheetId, eventData.PreviewKeys.Count);
            }

            // Update preview page count
            if (eventData.TotalPages > 0)
            {
                // Note: PreviewPageCount is currently a private setter property
                // If we need to update it explicitly, we may need to add a method to LeadSheet entity
                _logger.LogDebug("LeadSheet {LeadSheetId} has {TotalPages} pages", 
                    eventData.LeadSheetId, eventData.TotalPages);
            }

            // Persist changes to database
            await _leadSheetRepository.UpdateAsync(leadSheet, cancellationToken);

            _logger.LogInformation(
                "Successfully processed sheet preview for leadsheet {LeadSheetId}. Thumbnail: {HasThumbnail}, PreviewUrls: {PreviewCount}, TotalPages: {TotalPages}",
                eventData.LeadSheetId,
                !string.IsNullOrEmpty(eventData.ThumbnailKey),
                eventData.PreviewKeys.Count,
                eventData.TotalPages);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling SheetPreviewGeneratedEvent for leadsheet {LeadSheetId}",
                eventData.LeadSheetId);
            throw; // Rethrow for infrastructure-level error handling (requeue)
        }
    }
}
