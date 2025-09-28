using Microsoft.Extensions.Logging;

using LeadService.Application.Events;
using LeadService.Application.Constants;
using LeadService.Domain.Interfaces;

namespace LeadService.Application.Events.Handlers;

/// <summary>
/// Handles FileUploadedIntegrationEvent from FileStorageService to confirm leadsheet file uploads.
/// Follows UserService pattern for file confirmation workflow.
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
            // Use constants for business logic validation following UserService pattern
            if (!string.Equals(eventData.EntityType, FileConstants.EntityTypes.LeadSheet, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Ignoring file upload event - not a leadsheet file. EntityType: {EntityType}, Purpose: {Purpose}",
                    eventData.EntityType, eventData.Purpose);
                return;
            }

            // Find leadsheet with potential temporary file references
            var leadSheet = await _leadSheetRepository.GetByIdAsync(eventData.EntityId, cancellationToken);
            if (leadSheet == null)
            {
                _logger.LogWarning("LeadSheet not found for file upload confirmation: {LeadSheetId}", eventData.EntityId);
                return;
            }

            // Find temporary file that matches this upload
            var tempFile = leadSheet.Files.FirstOrDefault(f => 
                f.IsTemporary && f.IsActive && 
                f.ObjectKey.Contains(eventData.ObjectKey.Replace("temp:", "")));

            if (tempFile == null)
            {
                _logger.LogWarning("No matching temporary file found for leadsheet {LeadSheetId}. ObjectKey: {ObjectKey}",
                    eventData.EntityId, eventData.ObjectKey);
                return;
            }

            // Confirm the upload following UserService pattern
            tempFile.ConfirmUpload(eventData.FileId, eventData.ObjectKey);

            // Check if leadsheet can transition to Ready status
            if (leadSheet.CanTransitionToReady && leadSheet.Status == Domain.Enums.LeadSheetStatus.Draft)
            {
                leadSheet.TransitionToReady("Files confirmed via upload event");
                _logger.LogInformation("LeadSheet {LeadSheetId} transitioned to Ready status after file confirmation", leadSheet.Id);
            }

            await _leadSheetRepository.UpdateAsync(leadSheet, cancellationToken);

            _logger.LogInformation("File upload confirmed for LeadSheet {LeadSheetId}. FileId: {FileId}, ObjectKey: {ObjectKey}",
                eventData.EntityId, eventData.FileId, eventData.ObjectKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling file uploaded event for leadsheet. LeadSheetId: {LeadSheetId}, FileId: {FileId}",
                eventData.EntityId, eventData.FileId);
            throw;
        }
    }
}