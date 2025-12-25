using LeadService.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetFileInfo;

/// <summary>
/// Handler for GetLeadSheetFileInfoQuery.
/// Returns file information needed for digital delivery (used by FileDeliveryService).
/// </summary>
public class GetLeadSheetFileInfoQueryHandler : IRequestHandler<GetLeadSheetFileInfoQuery, LeadSheetFileInfoResult?>
{
    private readonly ILeadSheetRepository _leadSheetRepository;
    private readonly ILogger<GetLeadSheetFileInfoQueryHandler> _logger;

    public GetLeadSheetFileInfoQueryHandler(
        ILeadSheetRepository leadSheetRepository,
        ILogger<GetLeadSheetFileInfoQueryHandler> logger)
    {
        _leadSheetRepository = leadSheetRepository;
        _logger = logger;
    }

    public async Task<LeadSheetFileInfoResult?> Handle(GetLeadSheetFileInfoQuery request, CancellationToken cancellationToken)
    {
        var leadSheet = await _leadSheetRepository.GetByIdAsync(request.LeadSheetId, cancellationToken);

        if (leadSheet == null)
        {
            _logger.LogWarning("Lead sheet {LeadSheetId} not found when querying file info", request.LeadSheetId);
            return null;
        }

        // Get the main file information
        var mainFile = leadSheet.MainFile;
        string? originalFileName = mainFile?.OriginalFileName ?? $"{leadSheet.Title}.pdf";
        string? mimeType = mainFile?.MimeType ?? "application/pdf";

        _logger.LogDebug(
            "Retrieved file info for lead sheet {LeadSheetId}. HasMainFile: {HasMainFile}, ObjectKey: {ObjectKey}",
            request.LeadSheetId,
            !string.IsNullOrEmpty(leadSheet.MainFileObjectKey),
            leadSheet.MainFileObjectKey);

        return new LeadSheetFileInfoResult
        {
            LeadSheetId = leadSheet.Id,
            Title = leadSheet.Title,
            MainFileObjectKey = leadSheet.MainFileObjectKey,
            OriginalFileName = originalFileName,
            MimeType = mimeType,
            IsPublished = leadSheet.IsPublished,
            CreatedBy = leadSheet.CreatedBy
        };
    }
}
