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

            // Find the LeadSheet entity
            var leadSheet = await _leadSheetRepository.GetByIdAsync(eventData.EntityId, cancellationToken);
            if (leadSheet == null)
            {
                _logger.LogWarning("LeadSheet not found for file upload confirmation: {LeadSheetId}", eventData.EntityId);
                return;
            }

            _logger.LogInformation(
                "Processing file upload event for LeadSheet {LeadSheetId}: FileId={FileId}, Purpose={Purpose}, Status={CurrentStatus}",
                eventData.EntityId, eventData.FileId, eventData.Purpose, leadSheet.Status);

            // For the microservices workflow, we simply attach the file metadata
            // and transition from Draft to Ready when a main file is uploaded
            if (string.Equals(eventData.Purpose, FileConstants.LeadSheetFilePurposes.Main, StringComparison.OrdinalIgnoreCase))
            {
                // Attach the main file to the leadsheet
                AttachFileToLeadSheet(leadSheet, eventData);

                // Transition from Draft to Ready when main file is confirmed
                if (leadSheet.Status == LeadSheetStatus.Draft)
                {
                    leadSheet.TransitionToReady("Main file upload confirmed via integration event");
                    _logger.LogInformation(
                        "LeadSheet {LeadSheetId} transitioned from Draft to Ready status after main file upload confirmation",
                        leadSheet.Id);
                }
            }
            else
            {
                // For other files (audio, thumbnail), just attach without status change
                AttachFileToLeadSheet(leadSheet, eventData);
                _logger.LogInformation(
                    "Attached {Purpose} file to LeadSheet {LeadSheetId} without status change",
                    eventData.Purpose, leadSheet.Id);
            }

            // Save the updated leadsheet
            await _leadSheetRepository.UpdateAsync(leadSheet, cancellationToken);

            _logger.LogInformation(
                "Successfully processed file upload event for LeadSheet {LeadSheetId}. FileId: {FileId}, Purpose: {Purpose}, New Status: {Status}",
                eventData.EntityId, eventData.FileId, eventData.Purpose, leadSheet.Status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error handling file uploaded event for leadsheet. LeadSheetId: {LeadSheetId}, FileId: {FileId}, Purpose: {Purpose}",
                eventData.EntityId, eventData.FileId, eventData.Purpose);
            throw;
        }
    }

    /// <summary>
    /// Attach file metadata to the leadsheet entity.
    /// This creates the association between the leadsheet and the uploaded file.
    /// </summary>
    private static void AttachFileToLeadSheet(Domain.Entities.LeadSheet leadSheet, FileUploadedIntegrationEvent eventData)
    {
        // Convert purpose to FileType enum
        var fileType = eventData.Purpose?.ToLowerInvariant() switch
        {
            "main" => FileType.MainPdf,
            "audio" => FileType.AudioPreview,
            "preview" => FileType.PdfPreview,
            "thumbnail" => FileType.Thumbnail,
            _ => FileType.Additional
        };

        // Create the file entity
        var file = LeadSheetFile.Create(
            leadSheet.Id,
            fileType,
            eventData.FileId,
            eventData.ObjectKey,
            eventData.FileName,
            eventData.FileSize,
            eventData.ContentType
        );

        // Mark the file as upload completed (this makes it confirmed/IsConfirmed = true)
        file.MarkUploadCompleted();

        // Add the file to the leadsheet
        leadSheet.AddFile(file);
    }
}