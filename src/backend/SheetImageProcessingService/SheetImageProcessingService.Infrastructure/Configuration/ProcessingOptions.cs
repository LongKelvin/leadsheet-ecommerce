using System.ComponentModel.DataAnnotations;

namespace SheetImageProcessingService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for PDF processing.
/// </summary>
public class ProcessingOptions
{
    public const string SectionName = "Processing";

    /// <summary>
    /// Width of thumbnail images in pixels.
    /// </summary>
    [Range(100, 1000)]
    public int ThumbnailWidth { get; set; } = 300;

    /// <summary>
    /// Height of thumbnail images in pixels.
    /// </summary>
    [Range(100, 2000)]
    public int ThumbnailHeight { get; set; } = 400;

    /// <summary>
    /// Width of preview images in pixels (height auto-calculated).
    /// </summary>
    [Range(400, 2000)]
    public int PreviewWidth { get; set; } = 800;

    /// <summary>
    /// Watermark text to apply to images.
    /// </summary>
    [Required]
    public string WatermarkText { get; set; } = "LEADSHEET PREVIEW";

    /// <summary>
    /// Watermark font size in points.
    /// </summary>
    [Range(24, 200)]
    public int WatermarkFontSize { get; set; } = 72;

    /// <summary>
    /// Watermark text color in hex format.
    /// </summary>
    [Required]
    [RegularExpression("^#?[0-9A-Fa-f]{6}([0-9A-Fa-f]{2})?$")]
    public string WatermarkColor { get; set; } = "#80000000"; // 50% transparent black

    /// <summary>
    /// Storage bucket name for output files.
    /// </summary>
    [Required]
    public string BucketName { get; set; } = "leadsheet-files-prod";

    /// <summary>
    /// Validates the configuration options.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(WatermarkText))
            throw new InvalidOperationException("WatermarkText must be specified");

        if (string.IsNullOrWhiteSpace(BucketName))
            throw new InvalidOperationException("BucketName must be specified");

        if (ThumbnailWidth <= 0 || ThumbnailHeight <= 0)
            throw new InvalidOperationException("Thumbnail dimensions must be positive");

        if (PreviewWidth <= 0)
            throw new InvalidOperationException("Preview width must be positive");
    }
}
