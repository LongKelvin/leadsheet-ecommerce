using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using MediatR;

using Microsoft.Extensions.Logging;

namespace FileStorageService.Application.Features.Files.DownloadByObjectKey;

public class DownloadFileByObjectKeyHandler : IRequestHandler<DownloadFileByObjectKeyQuery, DownloadFileByObjectKeyResponse?>
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<DownloadFileByObjectKeyHandler> _logger;

    public DownloadFileByObjectKeyHandler(
        IFileStorageService fileStorageService,
        ILogger<DownloadFileByObjectKeyHandler> logger)
    {
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<DownloadFileByObjectKeyResponse?> Handle(
        DownloadFileByObjectKeyQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Downloading file by object key: {ObjectKey}", request.ObjectKey);

            var objectKey = new ObjectKey(request.ObjectKey);

            // Download file stream from MinIO
            var stream = await _fileStorageService.DownloadFileAsync(objectKey, cancellationToken);

            if (stream == null)
            {
                _logger.LogWarning("File not found for object key: {ObjectKey}", request.ObjectKey);
                return null;
            }

            // Extract filename from object key (last segment after /)
            var fileName = request.ObjectKey.Split('/').Last();

            // Determine content type based on file extension
            var contentType = DetermineContentType(fileName);

            _logger.LogInformation("File downloaded successfully: {ObjectKey}, ContentType: {ContentType}", 
                request.ObjectKey, contentType);

            return new DownloadFileByObjectKeyResponse
            {
                Stream = stream,
                ContentType = contentType,
                FileName = fileName
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading file by object key: {ObjectKey}", request.ObjectKey);
            throw;
        }
    }

    private static string DetermineContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            ".mp3" => "audio/mpeg",
            ".wav" => "audio/wav",
            ".ogg" => "audio/ogg",
            _ => "application/octet-stream"
        };
    }
}
