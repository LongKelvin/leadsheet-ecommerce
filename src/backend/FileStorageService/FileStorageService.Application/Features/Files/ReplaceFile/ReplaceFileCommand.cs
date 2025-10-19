using FileStorageService.Application.DTOs;
using MediatR;

namespace FileStorageService.Application.Features.Files.ReplaceFile;

/// <summary>
/// Command to replace an existing file with a new one.
/// This will generate a presigned URL for upload and handle file replacement workflow.
/// </summary>
public class ReplaceFileCommand : IRequest<ReplaceFileResponseDto>
{
    public string ExistingFileId { get; set; } = string.Empty;
    public string NewFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; } = string.Empty;
    public string? Metadata { get; set; }
}