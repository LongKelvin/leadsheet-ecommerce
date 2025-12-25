// Ignore Spelling: JPG DOCX

namespace FileStorageService.Domain.ValueObjects;

public sealed record FileType
{
    public string Extension { get; }
    public string MimeType { get; }
    public long MaxSize { get; }

    private FileType(string extension, string mimeType, long maxSize)
    {
        Extension = extension;
        MimeType = mimeType;
        MaxSize = maxSize;
    }

    public static readonly FileType PDF = new(".pdf", "application/pdf", 50 * 1024 * 1024);
    public static readonly FileType JPEG = new(".jpeg", "image/jpeg", 10 * 1024 * 1024);
    public static readonly FileType JPG = new(".jpg", "image/jpeg", 10 * 1024 * 1024);
    public static readonly FileType PNG = new(".png", "image/png", 10 * 1024 * 1024);
    public static readonly FileType MP3 = new(".mp3", "audio/mpeg", 100 * 1024 * 1024);
    public static readonly FileType WAV = new(".wav", "audio/wav", 100 * 1024 * 1024);
    public static readonly FileType DOCX = new(".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", 50 * 1024 * 1024);

    public static IReadOnlyList<FileType> SupportedTypes => [PDF, JPEG, JPG, PNG, MP3, WAV, DOCX];

    public static bool IsSupported(string fileName, long size)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var type = SupportedTypes.FirstOrDefault(t => t.Extension == ext);
        return type != null && size <= type.MaxSize;
    }

    public static FileType? FromFileName(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return SupportedTypes.FirstOrDefault(t => t.Extension == ext);
    }
}