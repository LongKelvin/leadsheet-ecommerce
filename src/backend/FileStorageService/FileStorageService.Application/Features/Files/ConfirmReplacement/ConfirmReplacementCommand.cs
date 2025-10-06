using MediatR;

namespace FileStorageService.Application.Features.Files.ConfirmReplacement;

public class ConfirmReplacementCommand : IRequest<ConfirmReplacementResponseDto>
{
    public Guid NewFileId { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; } = string.Empty;
    public Dictionary<string, string>? Metadata { get; set; }
}