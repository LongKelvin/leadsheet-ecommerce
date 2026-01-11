using MediatR;

namespace FileStorageService.Application.Features.Files.DownloadByObjectKey;

public class DownloadFileByObjectKeyQuery : IRequest<DownloadFileByObjectKeyResponse?>
{
    public required string ObjectKey { get; init; }
}

public class DownloadFileByObjectKeyResponse
{
    public required Stream Stream { get; init; }
    public required string ContentType { get; init; }
    public required string FileName { get; init; }
}
