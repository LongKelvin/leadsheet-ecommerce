using Microsoft.Extensions.Logging;

using LeadService.Application.Events;
using LeadService.Application.Constants;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Enums;

namespace LeadService.Application.Events.Handlers;

/// <summary>
/// Handles FileReplacedIntegrationEvent from FileStorageService.
/// Updates LeadSheetFile entities directly without modifying the LeadSheet entity.
/// This approach is cleaner and avoids unnecessary entity modifications.
/// </summary>
public class FileReplacedIntegrationEventHandler
{
    private readonly ILeadSheetRepository _leadSheetRepository;
    private readonly ILogger<FileReplacedIntegrationEventHandler> _logger;

    public FileReplacedIntegrationEventHandler(
        ILeadSheetRepository leadSheetRepository,
        ILogger<FileReplacedIntegrationEventHandler> logger)
    {
        _leadSheetRepository = leadSheetRepository;
        _logger = logger;
    }

    public async Task HandleAsync(FileReplacedIntegrationEvent eventData, CancellationToken cancellationToken = default)
    {
        try
        {
            // Validate this is a leadsheet-related file replacement
            if (!string.Equals(eventData.EntityType, FileConstants.EntityTypes.LeadSheet, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Ignoring file replacement event - not a leadsheet file. EntityType: {EntityType}, Purpose: {Purpose}",
                    eventData.EntityType, eventData.Purpose);
                return;
            }

            _logger.LogInformation(
                "Processing file replacement event for LeadSheet {LeadSheetId}: OldFileId={OldFileId}, NewFileId={NewFileId}, Purpose={Purpose}",
                eventData.EntityId, eventData.OldFileId, eventData.NewFileId, eventData.Purpose);

            // Get the LeadSheet with its files
            var leadSheet = await _leadSheetRepository.GetByIdAsync(eventData.EntityId, cancellationToken);
            if (leadSheet == null)
            {
                _logger.LogWarning("LeadSheet not found for file replacement: {LeadSheetId}", eventData.EntityId);
                return;
            }

            // Find the LeadSheetFile by the old FileId
            var leadSheetFile = leadSheet.Files.FirstOrDefault(f => f.FileId == eventData.OldFileId);
            if (leadSheetFile == null)
            {
                _logger.LogWarning("LeadSheetFile not found for old FileId {OldFileId} in LeadSheet {LeadSheetId}", 
                    eventData.OldFileId, eventData.EntityId);
                return;
            }

            // Update the file reference directly
            leadSheetFile.UpdateFileReference(
                eventData.NewFileId,
                eventData.NewObjectKey,
                eventData.NewFileName,
                eventData.NewFileSize,
                eventData.NewContentType
            );

            // Mark upload as completed
            leadSheetFile.MarkUploadCompleted();

            // Save changes
            await _leadSheetRepository.UpdateAsync(leadSheet, cancellationToken);

            _logger.LogInformation(
                "Successfully updated LeadSheetFile {LeadSheetFileId} for LeadSheet {LeadSheetId}: OldFileId={OldFileId} -> NewFileId={NewFileId}",
                leadSheetFile.Id, eventData.EntityId, eventData.OldFileId, eventData.NewFileId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error handling file replacement event for leadsheet. LeadSheetId: {LeadSheetId}, OldFileId: {OldFileId}, NewFileId: {NewFileId}, Purpose: {Purpose}",
                eventData.EntityId, eventData.OldFileId, eventData.NewFileId, eventData.Purpose);
            throw;
        }
    }
}