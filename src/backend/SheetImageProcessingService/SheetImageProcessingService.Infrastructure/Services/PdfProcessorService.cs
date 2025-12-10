using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SheetImageProcessingService.Application.Features.ProcessSheetImage;
using SheetImageProcessingService.Application.Interfaces;
using SheetImageProcessingService.Domain.ValueObjects;
using SheetImageProcessingService.Infrastructure.Configuration;
using Shared.Storage.Abstractions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;
using PDFiumSharp;
using System.Numerics;

namespace SheetImageProcessingService.Infrastructure.Services;

/// <summary>
/// Service for processing PDF files and generating preview images with watermarks.
/// Uses PDFiumSharp for actual PDF rendering (free, open-source).
/// </summary>
public class PdfProcessorService : IPdfProcessorService
{
    private readonly IObjectStorage _objectStorage;
    private readonly ProcessingOptions _options;
    private readonly ILogger<PdfProcessorService> _logger;

    public PdfProcessorService(
        IObjectStorage objectStorage,
        IOptions<ProcessingOptions> options,
        ILogger<PdfProcessorService> logger)
    {
        _objectStorage = objectStorage;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ProcessSheetImageResult> ProcessPdfAsync(
        ObjectKey originalObjectKey,
        Guid leadSheetId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting PDF processing for {LeadSheetId} from {ObjectKey}",
            leadSheetId, originalObjectKey.Value);

        try
        {
            // Download PDF from storage
            _logger.LogDebug("Downloading PDF from storage: {ObjectKey}", originalObjectKey.Value);
            await using var pdfStream = await _objectStorage.DownloadObjectAsync(
                _options.BucketName,
                originalObjectKey,
                cancellationToken);

            // Load entire PDF into memory (PDFiumSharp requires byte array)
            using var memoryStream = new MemoryStream();
            await pdfStream.CopyToAsync(memoryStream, cancellationToken);
            var pdfBytes = memoryStream.ToArray();

            // Load PDF document with PDFium
            using var pdfDocument = new PdfDocument(pdfBytes);
            var totalPages = pdfDocument.Pages.Count;

            _logger.LogInformation("PDF loaded successfully: {TotalPages} pages", totalPages);

            // Generate thumbnail from first page
            var thumbnailKey = await GenerateThumbnailAsync(
                pdfDocument,
                leadSheetId,
                cancellationToken);

            _logger.LogInformation("Thumbnail generated: {ThumbnailKey}", thumbnailKey);

            // Generate preview images for first 3 pages
            var previewKeys = await GeneratePreviewsAsync(
                pdfDocument,
                leadSheetId,
                totalPages,
                cancellationToken);

            _logger.LogInformation("Previews generated: Preview1={Preview1}, Preview2={Preview2}, Preview3={Preview3}",
                previewKeys.Preview1, previewKeys.Preview2, previewKeys.Preview3);

            return ProcessSheetImageResult.Success(
                thumbnailKey,
                previewKeys.Preview1,
                previewKeys.Preview2,
                previewKeys.Preview3,
                totalPages);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process PDF for {LeadSheetId} from {ObjectKey}",
                leadSheetId, originalObjectKey.Value);
            return ProcessSheetImageResult.Failure($"PDF processing failed: {ex.Message}");
        }
    }

    private async Task<string> GenerateThumbnailAsync(
        PdfDocument pdfDocument,
        Guid leadSheetId,
        CancellationToken cancellationToken)
    {
        var firstPage = pdfDocument.Pages[0];
        var dimensions = ImageDimensions.Thumbnail;

        using var image = RenderPageToImage(firstPage, dimensions);
        ApplyWatermark(image, _options.WatermarkText);

        var objectKey = GenerateObjectKey(leadSheetId, "thumbnail", 1);
        await UploadImageToStorageAsync(image, objectKey, cancellationToken);

        return objectKey;
    }

    private async Task<(string Preview1, string? Preview2, string? Preview3)> GeneratePreviewsAsync(
        PdfDocument pdfDocument,
        Guid leadSheetId,
        int totalPages,
        CancellationToken cancellationToken)
    {
        var pagesToProcess = Math.Min(3, totalPages);
        string? preview1 = null, preview2 = null, preview3 = null;

        for (int pageNumber = 1; pageNumber <= pagesToProcess; pageNumber++)
        {
            var page = pdfDocument.Pages[pageNumber - 1]; // 0-indexed
            var dimensions = ImageDimensions.PreviewWidth(_options.PreviewWidth);

            using var image = RenderPageToImage(page, dimensions);
            ApplyWatermark(image, _options.WatermarkText);

            var objectKey = GenerateObjectKey(leadSheetId, "preview", pageNumber);
            await UploadImageToStorageAsync(image, objectKey, cancellationToken);

            switch (pageNumber)
            {
                case 1:
                    preview1 = objectKey;
                    break;
                case 2:
                    preview2 = objectKey;
                    break;
                case 3:
                    preview3 = objectKey;
                    break;
            }

            _logger.LogDebug("Generated preview {PageNumber}/{TotalPages}: {ObjectKey}",
                pageNumber, pagesToProcess, objectKey);
        }

        return (preview1!, preview2, preview3);
    }

    private Image<Rgba32> RenderPageToImage(PdfPage page, ImageDimensions dimensions)
    {
        // Get page dimensions in points (1 point = 1/72 inch)
        var pageWidth = page.Width;
        var pageHeight = page.Height;
        var aspectRatio = pageWidth / pageHeight;

        // Calculate target dimensions
        int targetWidth;
        int targetHeight;

        if (dimensions.Height == int.MaxValue)
        {
            // Height is auto - calculate from width
            targetWidth = dimensions.Width;
            targetHeight = (int)(targetWidth / aspectRatio);
        }
        else if (dimensions.Width == int.MaxValue)
        {
            // Width is auto - calculate from height
            targetHeight = dimensions.Height;
            targetWidth = (int)(targetHeight * aspectRatio);
        }
        else
        {
            // Both specified - use as-is
            targetWidth = dimensions.Width;
            targetHeight = dimensions.Height;
        }

        _logger.LogDebug("Rendering page: {PageWidth}x{PageHeight} -> {TargetWidth}x{TargetHeight}",
            pageWidth, pageHeight, targetWidth, targetHeight);

        // Render the PDF page to a bitmap using PDFium
        using var pdfBitmap = new PDFiumBitmap(targetWidth, targetHeight, true);
        
        // Render with white background
        page.Render(pdfBitmap);

        // Convert PDFium bitmap to ImageSharp image
        var image = ConvertPDFiumBitmapToImage(pdfBitmap, targetWidth, targetHeight);

        _logger.LogDebug("Successfully rendered PDF page to {Width}x{Height} image",
            targetWidth, targetHeight);

        return image;
    }

    private Image<Rgba32> ConvertPDFiumBitmapToImage(PDFiumBitmap pdfBitmap, int width, int height)
    {
        var image = new Image<Rgba32>(width, height);

        // Get the raw bitmap data from PDFium
        var stride = pdfBitmap.Stride;
        var buffer = pdfBitmap.Scan0;

        // PDFium uses BGRA format
        unsafe
        {
            var ptr = (byte*)buffer;
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var pixelRow = accessor.GetRowSpan(y);
                    var bufferOffset = y * stride;

                    for (int x = 0; x < width; x++)
                    {
                        var pixelOffset = bufferOffset + (x * 4);
                        
                        // PDFium format: BGRA
                        var b = ptr[pixelOffset];
                        var g = ptr[pixelOffset + 1];
                        var r = ptr[pixelOffset + 2];
                        var a = ptr[pixelOffset + 3];

                        pixelRow[x] = new Rgba32(r, g, b, a);
                    }
                }
            });
        }

        return image;
    }

    private void ApplyWatermark(Image<Rgba32> image, string watermarkText)
    {
        try
        {
            // Try to use Arial, fallback to system default if not available
            var fontFamily = SystemFonts.Families.FirstOrDefault(f => 
                f.Name.Equals("Arial", StringComparison.OrdinalIgnoreCase));
            
            // If Arial not found, use first available font
            if (fontFamily.Name == null || string.IsNullOrEmpty(fontFamily.Name))
            {
                if (!SystemFonts.Families.Any())
                {
                    throw new InvalidOperationException("No system fonts available");
                }
                fontFamily = SystemFonts.Families.First();
            }

            var font = fontFamily.CreateFont(_options.WatermarkFontSize, FontStyle.Bold);
            var color = Color.ParseHex(_options.WatermarkColor);
            
            var options = new RichTextOptions(font)
            {
                Origin = new PointF(image.Width / 2f, image.Height / 2f),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                WrappingLength = image.Width
            };

            image.Mutate(ctx =>
            {
                // Rotate context for diagonal watermark (45 degrees)
                var center = new PointF(image.Width / 2f, image.Height / 2f);
                var builder = new AffineTransformBuilder();
                builder.PrependRotationDegrees(-45f, center);
                ctx.Transform(builder);

                // Draw watermark text with semi-transparent effect
                ctx.DrawText(options, watermarkText, color);
            });

            _logger.LogDebug("Applied watermark: '{WatermarkText}' at {FontSize}pt",
                watermarkText, _options.WatermarkFontSize);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to apply watermark, continuing without it");
            // Continue processing even if watermark fails
        }
    }

    private async Task UploadImageToStorageAsync(
        Image<Rgba32> image,
        string objectKey,
        CancellationToken cancellationToken)
    {
        await using var memoryStream = new MemoryStream();
        await image.SaveAsPngAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;

        await _objectStorage.UploadStreamAsync(
            _options.BucketName,
            objectKey,
            memoryStream,
            "image/png");

        _logger.LogDebug("Uploaded image to storage: {ObjectKey} ({Size} bytes)",
            objectKey, memoryStream.Length);
    }

    private string GenerateObjectKey(Guid leadSheetId, string type, int pageNumber)
    {
        // Pattern: leadsheets/{leadSheetId}/previews/{type}-{pageNumber}-{timestamp}.png
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return $"leadsheets/{leadSheetId:D}/previews/{type}-{pageNumber}-{timestamp}.png";
    }
}