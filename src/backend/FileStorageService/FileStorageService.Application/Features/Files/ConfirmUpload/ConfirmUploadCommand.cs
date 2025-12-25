using FileStorageService.Application.DTOs;
using MediatR;

namespace FileStorageService.Application.Features.Files.ConfirmUpload;

/// <summary>
/// Command to confirm that a file has been successfully uploaded via pre-signed URL.
/// Updates metadata and publishes events for cross-service coordination.
/// </summary>
public class ConfirmUploadCommand : IRequest<FileResponseDto>
{
    public Guid FileId { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; } = string.Empty;
    public long? ActualFileSize { get; set; }
}