// Ignore Spelling: Auth

using FileStorageService.Application.DTOs;
using MediatR;

namespace FileStorageService.Application.Features.Files.Upload;

public class UploadFileCommand : IRequest<FileResponseDto>
{
    public FileUploadDto File { get; set; }
    public Guid UserId { get; set; }
    public Guid? LeadSheetId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? OrderId { get; set; }
    public string? Purpose { get; set; } // avatar, audio, main, watermarked, etc.
    public string AuthToken { get; set; }

    public UploadFileCommand()
    {
        File = new FileUploadDto();
        AuthToken = string.Empty;
    }
}