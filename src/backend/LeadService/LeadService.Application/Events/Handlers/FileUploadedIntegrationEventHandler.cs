using Microsoft.Extensions.Logging;

using LeadService.Application.Events;
using LeadService.Application.Constants;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Enums;
using LeadService.Domain.Entities;

namespace LeadService.Application.Events.Handlers;

/// <summary>
/// Handles FileUploadedIntegrationEvent from FileStorageService to confirm leadsheet file uploads.
/// Implements proper Draft → Ready status transition for the microservices workflow.
/// </summary>
public class FileUploadedIntegrationEventHandler
{
    private readonly ILeadSheetRepository _leadSheetRepository;
    private readonly ILogger<FileUploadedIntegrationEventHandler> _logger;

    public FileUploadedIntegrationEventHandler(
        ILeadSheetRepository leadSheetRepository,
        ILogger<FileUploadedIntegrationEventHandler> logger)
    {
        _leadSheetRepository = leadSheetRepository;
        _logger = logger;
    }

    public async Task HandleAsync(FileUploadedIntegrationEvent eventData, CancellationToken cancellationToken = default)
    {
        try
        {
            // Use constants for business logic validation
            if (!string.Equals(eventData.EntityType, FileConstants.EntityTypes.LeadSheet, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Ignoring file upload event - not a leadsheet file. EntityType: {EntityType}, Purpose: {Purpose}",
                    eventData.EntityType, eventData.Purpose);
                return;
            }

            // Find the LeadSheet entity to check if it exists
            var leadSheetExists = await _leadSheetRepository.ExistsAsync(eventData.EntityId, cancellationToken);
            if (!leadSheetExists)
            {
                _logger.LogWarning("LeadSheet not found for file upload confirmation: {LeadSheetId}", eventData.EntityId);
                return;
            }

            _logger.LogInformation(
                "Processing file upload event for LeadSheet {LeadSheetId}: FileId={FileId}, Purpose={Purpose}",
                eventData.EntityId, eventData.FileId, eventData.Purpose);

            // Convert purpose to FileType enum
            var fileType = eventData.Purpose?.ToLowerInvariant() switch
            {
                "main" => FileType.MainPdf,
                "audio" => FileType.AudioPreview,
                "preview" => FileType.PdfPreview,
                "thumbnail" => FileType.Thumbnail,
                _ => FileType.Additional
            };

            // Simplified approach: Create the file directly without modifying the LeadSheet entity
            // This avoids the concurrency issue with version increments
            var leadSheetFile = await _leadSheetRepository.AddFileAsync(
                eventData.EntityId,
                fileType,
                eventData.FileId,
                eventData.ObjectKey,
                eventData.FileName,
                eventData.FileSize,
                eventData.ContentType,
                cancellationToken);

            _logger.LogInformation(
                "Successfully processed file attachment for LeadSheet {LeadSheetId}: FileId={FileId}, Purpose={Purpose}, FileType={FileType}, IsConfirmed={IsConfirmed}",
                eventData.EntityId, eventData.FileId, eventData.Purpose, fileType, leadSheetFile.IsConfirmed);

            // Cache the public URL in LeadSheet entity for zero-latency frontend access
            var leadSheet = await _leadSheetRepository.GetByIdAsync(eventData.EntityId, cancellationToken);
            if (leadSheet == null)
            {
                _logger.LogWarning("LeadSheet not found when attempting to cache URL: {LeadSheetId}", eventData.EntityId);
                return;
            }

            // Update URL cache based on file purpose
            switch (eventData.Purpose?.ToLowerInvariant())
            {
                case "main":
                    leadSheet.UpdateMainFile(
                        fileId: eventData.FileId,
                        objectKey: eventData.ObjectKey,
                        url: eventData.PublicUrl);
                    
                    // Transition to Ready status if still in Draft
                    if (leadSheet.Status == LeadSheetStatus.Draft)
                    {
                        leadSheet.TransitionToReady("Main file upload confirmed via integration event");
                    }
                    
                    _logger.LogInformation(
                        "Cached main file URL for LeadSheet {LeadSheetId}: PublicUrl={PublicUrl}",
                        leadSheet.Id, eventData.PublicUrl);
                    break;

                case "thumbnail":
                    leadSheet.UpdateThumbnail(
                        fileId: eventData.FileId,
                        objectKey: eventData.ObjectKey,
                        url: eventData.PublicUrl);
                    
                    _logger.LogInformation(
                        "Cached thumbnail URL for LeadSheet {LeadSheetId}: PublicUrl={PublicUrl}",
                        leadSheet.Id, eventData.PublicUrl);
                    break;

                case "audio":
                    leadSheet.UpdateAudioPreview(
                        fileId: eventData.FileId,
                        objectKey: eventData.ObjectKey,
                        url: eventData.PublicUrl);
                    
                    _logger.LogInformation(
                        "Cached audio preview URL for LeadSheet {LeadSheetId}: PublicUrl={PublicUrl}",
                        leadSheet.Id, eventData.PublicUrl);
                    break;

                default:
                    _logger.LogDebug(
                        "No URL caching required for purpose: {Purpose}",
                        eventData.Purpose);
                    return; // Don't update repository for other purposes
            }

            // Save the updated LeadSheet with cached URL
            await _leadSheetRepository.UpdateAsync(leadSheet, cancellationToken);
            
            _logger.LogInformation(
                "Successfully updated LeadSheet {LeadSheetId} with cached URL for {Purpose} file",
                leadSheet.Id, eventData.Purpose);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error handling file uploaded event for leadsheet. LeadSheetId: {LeadSheetId}, FileId: {FileId}, Purpose: {Purpose}",
                eventData.EntityId, eventData.FileId, eventData.Purpose);
            throw;
        }
    }
}