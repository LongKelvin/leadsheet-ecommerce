using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;

using MediatR;

using Microsoft.Extensions.Logging;

namespace LeadService.Application.Features.LeadSheets.Commands.PublishLeadSheet;

public class PublishLeadSheetHandler : IRequestHandler<PublishLeadSheetCommand, LeadSheetDto>
{
    private readonly ILeadSheetRepository _repository;
    private readonly ILogger<PublishLeadSheetHandler> _logger;

    public PublishLeadSheetHandler(
        ILeadSheetRepository repository,
        ILogger<PublishLeadSheetHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<LeadSheetDto> Handle(PublishLeadSheetCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing {Action} request for LeadSheet {LeadSheetId}",
            request.Publish ? "Publish" : "Unpublish", request.LeadSheetId);

        // Get the leadsheet entity from repository
        var leadSheet = await _repository.GetByIdAsync(request.LeadSheetId, cancellationToken);

        if (leadSheet == null)
        {
            _logger.LogWarning("LeadSheet {LeadSheetId} not found", request.LeadSheetId);
            throw new LeadSheetNotFoundException($"LeadSheet with ID {request.LeadSheetId} not found");
        }

        try
        {
            if (request.Publish)
            {
                // Call domain method to publish
                // This will validate: IsComplete, HasMainFile, and transition to Published status
                leadSheet.TransitionToPublished();
                _logger.LogInformation("LeadSheet {LeadSheetId} transitioned to Published status", request.LeadSheetId);
            }
            else
            {
                // Call domain method to unpublish
                leadSheet.Unpublish("Unpublished by user");
                _logger.LogInformation("LeadSheet {LeadSheetId} unpublished", request.LeadSheetId);
            }

            // Save changes to repository
            await _repository.UpdateAsync(leadSheet, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Successfully {Action} LeadSheet {LeadSheetId}",
                request.Publish ? "published" : "unpublished", request.LeadSheetId);

            // Use existing mapper to convert entity to DTO
            return LeadSheetMapper.ToDto(leadSheet);
        }
        catch (DomainException ex)
        {
            _logger.LogError(ex, "Domain validation failed while {Action} LeadSheet {LeadSheetId}: {Message}",
                request.Publish ? "publishing" : "unpublishing", request.LeadSheetId, ex.Message);
            throw;
        }
    }
}
