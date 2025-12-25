// Ignore Spelling: Metadata

namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Value object representing rich file metadata with validation and business rules.
/// This is for advanced domain modeling scenarios.
/// </summary>
public sealed record RichFileMetadata
{
    public string FileName { get; }
    public string MimeType { get; }
    public long SizeBytes { get; }
    public string? Checksum { get; }
    public IReadOnlyDictionary<string, string> CustomProperties { get; }

    public RichFileMetadata(
        string fileName,
        string mimeType,
        long sizeBytes,
        string? checksum = null,
        IDictionary<string, string>? customProperties = null)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name cannot be null or empty.", nameof(fileName));

        if (string.IsNullOrWhiteSpace(mimeType))
            throw new ArgumentException("MIME type cannot be null or empty.", nameof(mimeType));

        if (sizeBytes <= 0)
            throw new ArgumentException("File size must be greater than zero.", nameof(sizeBytes));

        FileName = fileName.Trim();
        MimeType = mimeType.ToLowerInvariant();
        SizeBytes = sizeBytes;
        Checksum = checksum;
        CustomProperties = customProperties?.AsReadOnly() ??
            new Dictionary<string, string>().AsReadOnly();
    }

    /// <summary>
    /// Gets the file extension from the filename.
    /// </summary>
    public string Extension => Path.GetExtension(FileName).TrimStart('.').ToLowerInvariant();

    /// <summary>
    /// Checks if the file is an image.
    /// </summary>
    public bool IsImage => MimeType.StartsWith("image/");

    /// <summary>
    /// Checks if the file is an audio file.
    /// </summary>
    public bool IsAudio => MimeType.StartsWith("audio/");

    /// <summary>
    /// Checks if the file is a PDF.
    /// </summary>
    public bool IsPdf => MimeType.Equals("application/pdf");

    /// <summary>
    /// Gets formatted file size for display.
    /// </summary>
    public string FormattedSize
    {
        get
        {
            const long kb = 1024;
            const long mb = kb * 1024;
            const long gb = mb * 1024;

            return SizeBytes switch
            {
                < kb => $"{SizeBytes} B",
                < mb => $"{SizeBytes / (double)kb:F1} KB",
                < gb => $"{SizeBytes / (double)mb:F1} MB",
                _ => $"{SizeBytes / (double)gb:F1} GB"
            };
        }
    }

    /// <summary>
    /// Creates a watermarked version of this metadata.
    /// </summary>
    public RichFileMetadata CreateWatermarkedVersion(Guid forUserId)
    {
        if (!IsPdf)
            throw new InvalidOperationException("Only PDF files can be watermarked.");

        var watermarkedFileName = $"watermarked_{forUserId:N}_{FileName}";
        var watermarkedProperties = new Dictionary<string, string>(CustomProperties)
        {
            ["watermarked_for_user"] = forUserId.ToString(),
            ["watermarked_at"] = DateTime.UtcNow.ToString("O"),
            ["original_file"] = FileName
        };

        return new RichFileMetadata(
            watermarkedFileName,
            MimeType,
            SizeBytes, // Size might change after watermarking
            null, // Checksum will be different
            watermarkedProperties);
    }

    /// <summary>
    /// Validates if the file metadata is compatible with the specified file type restrictions.
    /// </summary>
    public bool IsCompatibleWith(FileType allowedType)
    {
        return MimeType.Equals(allowedType.MimeType, StringComparison.OrdinalIgnoreCase) &&
               SizeBytes <= allowedType.MaxSize;
    }
}
