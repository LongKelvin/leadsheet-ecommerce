namespace FileStorageService.Application.Common.Constants;

public static class FileConstants
{
    public static readonly string[] AllowedContentTypes = { "image/png", "image/jpeg", "audio/mp3", "audio/wav", "application/pdf" };
    public const long MaxImageSize = 10 * 1024 * 1024; // 10 MB
    public const long MaxPdfSize = 50 * 1024 * 1024; // 50 MB
    public const long MaxFileSize = MaxPdfSize; // For validation
}