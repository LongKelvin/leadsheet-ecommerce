using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetFileInfo;

/// <summary>
/// Query to get file information for a lead sheet (used by FileDeliveryService for digital delivery).
/// This returns only the information needed for secure file delivery.
/// </summary>
public record GetLeadSheetFileInfoQuery(Guid LeadSheetId) : IRequest<LeadSheetFileInfoResult?>;

/// <summary>
/// Result containing file information needed for digital delivery.
/// </summary>
public record LeadSheetFileInfoResult
{
    /// <summary>
    /// Lead sheet ID.
    /// </summary>
    public Guid LeadSheetId { get; init; }

    /// <summary>
    /// Lead sheet title.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// MinIO storage object key for the main PDF file.
    /// </summary>
    public string? MainFileObjectKey { get; init; }

    /// <summary>
    /// Whether the lead sheet has a main file available for delivery.
    /// </summary>
    public bool HasMainFile => !string.IsNullOrEmpty(MainFileObjectKey);

    /// <summary>
    /// Original filename of the main file (for Content-Disposition header).
    /// </summary>
    public string? OriginalFileName { get; init; }

    /// <summary>
    /// MIME type of the main file.
    /// </summary>
    public string? MimeType { get; init; }

    /// <summary>
    /// Whether the lead sheet is published and available for sale.
    /// </summary>
    public bool IsPublished { get; init; }

    /// <summary>
    /// Owner/seller of the lead sheet.
    /// </summary>
    public Guid CreatedBy { get; init; }
}
