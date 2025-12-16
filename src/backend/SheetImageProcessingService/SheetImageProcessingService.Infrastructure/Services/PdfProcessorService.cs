using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using PDFiumSharp;
using PDFiumSharp.Enums;

using Shared.Storage.Abstractions;

using SheetImageProcessingService.Application.Features.ProcessSheetImage;
using SheetImageProcessingService.Application.Interfaces;
using SheetImageProcessingService.Domain.ValueObjects;
using SheetImageProcessingService.Infrastructure.Configuration;

using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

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
            _logger.LogInformation("Downloading PDF from storage: Bucket={Bucket}, ObjectKey={ObjectKey}", 
                _options.BucketName, originalObjectKey.Value);
            
            await using var pdfStream = await _objectStorage.DownloadObjectAsync(
                _options.BucketName,
                originalObjectKey,
                cancellationToken);

            if (pdfStream == null)
            {
                throw new InvalidOperationException("Downloaded stream is null");
            }

            // Load entire PDF into memory (PDFiumSharp requires byte array)
            using var memoryStream = new MemoryStream();
            await pdfStream.CopyToAsync(memoryStream, cancellationToken);
            var pdfBytes = memoryStream.ToArray();

            _logger.LogInformation("PDF bytes loaded: {ByteCount} bytes from bucket {Bucket}", 
                pdfBytes.Length, _options.BucketName);

            if (pdfBytes.Length == 0)
            {
                throw new InvalidOperationException("Downloaded PDF is empty (0 bytes)");
            }

            // Validate PDF header (should start with %PDF-)
            var pdfHeader = System.Text.Encoding.ASCII.GetString(pdfBytes.Take(5).ToArray());
            if (!pdfHeader.StartsWith("%PDF-"))
            {
                _logger.LogError("Invalid PDF header: {Header} (expected %PDF-)", pdfHeader);
                throw new InvalidOperationException($"Invalid PDF file: header is '{pdfHeader}', expected '%PDF-'");
            }

            _logger.LogDebug("PDF header validated: {Header}", pdfHeader);

            // DIAGNOSTIC: Save PDF to disk for inspection
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                try
                {
                    var debugPath = Path.Combine(Path.GetTempPath(), $"sheet_debug_{leadSheetId}.pdf");
                    await File.WriteAllBytesAsync(debugPath, pdfBytes, cancellationToken);
                    _logger.LogDebug("DEBUG: Saved PDF to {Path} for inspection", debugPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to save debug PDF");
                }
            }

            // Load PDF document with PDFium
            _logger.LogInformation("Loading PDF document with PDFium...");
            PdfDocument pdfDocument;
            try
            {
                pdfDocument = new PdfDocument(pdfBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PDFium failed to load PDF - may be password-protected or corrupted");
                throw new InvalidOperationException("PDFium failed to load PDF. The file may be password-protected, encrypted, or corrupted.", ex);
            }
            
            using (pdfDocument)
            {
                if (pdfDocument == null)
                {
                    throw new InvalidOperationException("PDFium failed to create PdfDocument instance");
                }
                
                var totalPages = pdfDocument.Pages.Count;

                if (totalPages == 0)
                {
                    throw new InvalidOperationException("PDF has 0 pages");
                }

                _logger.LogInformation("PDF loaded successfully: {TotalPages} pages", totalPages);

                // Generate thumbnail from first page (stored at leadsheets/{id}/thumbnail/thumbnail.png)
                var thumbnailKey = await GenerateThumbnailAsync(
                    pdfDocument,
                    leadSheetId,
                    cancellationToken);

                _logger.LogInformation("Thumbnail generated: {ThumbnailKey}", thumbnailKey);

                // Generate preview images for ALL pages (stored at leadsheets/{id}/previews/preview_N.png)
                var previewKeys = await GeneratePreviewsAsync(
                    pdfDocument,
                    leadSheetId,
                    totalPages,
                    cancellationToken);

                _logger.LogInformation("Generated {PreviewCount} previews for {TotalPages} pages",
                    previewKeys.Count, totalPages);

                return ProcessSheetImageResult.Success(
                    thumbnailKey,
                    previewKeys,
                    totalPages);
            }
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
        _logger.LogInformation("Generating thumbnail from first page...");
        
        PdfPage firstPage;
        try
        {
            firstPage = pdfDocument.Pages[0];
            
            if (firstPage == null)
            {
                throw new InvalidOperationException("First page is null");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to access first page of PDF");
            throw new InvalidOperationException("Failed to access PDF page - PDF may be corrupted or password-protected", ex);
        }

        // Thumbnail sizing: max width 1024px, aspect ratio preserved
        var pageWidth = firstPage.Width;
        var pageHeight = firstPage.Height;
        var aspectRatio = pageWidth / pageHeight;

        const int maxWidth = 1024;
        var targetWidth = maxWidth;
        var targetHeight = (int)(targetWidth / aspectRatio);

        _logger.LogInformation("Thumbnail dimensions: {Width}x{Height} (from {PageWidth}x{PageHeight})",
            targetWidth, targetHeight, pageWidth, pageHeight);

        var dimensions = new ImageDimensions(targetWidth, targetHeight);

        using var image = RenderPageToImage(firstPage, dimensions);

        _logger.LogInformation("Thumbnail rendered successfully: {Width}x{Height}",
            image.Width, image.Height);

        // Apply watermark in TOP-RIGHT corner (not diagonal center)
        ApplyWatermarkTopRight(image, _options.WatermarkText);

        // Deterministic object key: leadsheets/{id}/thumbnail/thumbnail.png
        var objectKey = $"leadsheets/{leadSheetId:D}/thumbnail/thumbnail.png";
        await UploadImageToStorageAsync(image, objectKey, cancellationToken);

        return objectKey;
    }

    private async Task<List<string>> GeneratePreviewsAsync(
        PdfDocument pdfDocument,
        Guid leadSheetId,
        int totalPages,
        CancellationToken cancellationToken)
    {
        var previewKeys = new List<string>(totalPages);

        // Process ALL pages, not just first 3
        for (int pageNumber = 1; pageNumber <= totalPages; pageNumber++)
        {
            PdfPage page;
            try
            {
                _logger.LogDebug("Accessing page {PageNumber} of {TotalPages}...", pageNumber, totalPages);
                page = pdfDocument.Pages[pageNumber - 1]; // 0-indexed
                
                if (page == null)
                {
                    throw new InvalidOperationException($"Page {pageNumber} is null");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to access page {PageNumber} of {TotalPages}", pageNumber, totalPages);
                throw new InvalidOperationException($"Failed to access PDF page {pageNumber} - PDF may be corrupted or password-protected", ex);
            }

            // Preview sizing: max dimension 1920px, aspect ratio preserved
            var pageWidth = page.Width;
            var pageHeight = page.Height;
            var aspectRatio = pageWidth / pageHeight;

            const int maxDimension = 1920;
            int targetWidth, targetHeight;

            if (pageWidth > pageHeight)
            {
                // Landscape: limit width
                targetWidth = Math.Min((int)pageWidth, maxDimension);
                targetHeight = (int)(targetWidth / aspectRatio);
            }
            else
            {
                // Portrait: limit height
                targetHeight = Math.Min((int)pageHeight, maxDimension);
                targetWidth = (int)(targetHeight * aspectRatio);
            }

            _logger.LogInformation("Preview {PageNumber} dimensions: {Width}x{Height} (from {PageWidth}x{PageHeight})",
                pageNumber, targetWidth, targetHeight, pageWidth, pageHeight);

            var dimensions = new ImageDimensions(targetWidth, targetHeight);

            using var image = RenderPageToImage(page, dimensions);

            _logger.LogInformation("Preview {PageNumber} rendered: {Width}x{Height}",
                pageNumber, image.Width, image.Height);

            // Apply diagonal watermark to previews
            ApplyWatermarkDiagonal(image, _options.WatermarkText);

            _logger.LogInformation("Watermark applied to preview {PageNumber}", pageNumber);

            // Deterministic object key: leadsheets/{id}/previews/preview_N.png (1-indexed)
            var objectKey = $"leadsheets/{leadSheetId:D}/previews/preview_{pageNumber}.png";
            await UploadImageToStorageAsync(image, objectKey, cancellationToken);

            previewKeys.Add(objectKey);

            _logger.LogDebug("Generated preview {PageNumber}/{TotalPages}: {ObjectKey}",
                pageNumber, totalPages, objectKey);
        }

        return previewKeys;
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

        // Create bitmap with alpha channel (true = has alpha)
        using var pdfBitmap = new PDFiumBitmap(targetWidth, targetHeight, hasAlpha: true);

        _logger.LogDebug("PDFiumBitmap created: {Width}x{Height}, Stride: {Stride}",
            targetWidth, targetHeight, pdfBitmap.Stride);

        // Fill with white background before rendering
        // Color format: 0xAARRGGBB (white with full opacity = 0xFFFFFFFF)
        pdfBitmap.FillRectangle(0, 0, targetWidth, targetHeight, 0xFFFFFFFF);

        _logger.LogDebug("Bitmap filled with white");

        // Use proper rendering flags for quality
        var renderFlags = RenderingFlags.Annotations;

        _logger.LogDebug("Starting PDF render with flags: {Flags}", renderFlags);

        try
        {
            // Render the page - using the overload with explicit parameters
            page.Render(
                pdfBitmap,
                (0, 0, targetWidth, targetHeight),
                PageOrientations.Normal,
                renderFlags);

            _logger.LogDebug("PDF page rendered successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to render PDF page");
            throw;
        }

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

        _logger.LogDebug("Converting PDFium bitmap: stride={Stride}, buffer={Buffer}",
            stride, buffer);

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

        _logger.LogDebug("Bitmap conversion completed");

        return image;
    }

    private void ApplyWatermarkDiagonal(Image<Rgba32> image, string watermarkText)
    {
        if (string.IsNullOrWhiteSpace(watermarkText))
            return;

        var fontFamily = SystemFonts.TryGet("Arial", out var f) ? f : SystemFonts.Families.First();
        var fontSize = MathF.Min(image.Width, image.Height) / 10f;
        var font = fontFamily.CreateFont(fontSize, FontStyle.Bold);

        var color = Color.ParseHex(_options.WatermarkColor).WithAlpha(0.45f);

        var center = new PointF(image.Width / 2f, image.Height / 2f);

        image.Mutate(ctx =>
        {
            var builder = new AffineTransformBuilder();
            builder.AppendTranslation(center);
            builder.AppendRotationDegrees(-45f);
            builder.AppendTranslation(-center);

            var options = new RichTextOptions(font)
            {
                Origin = center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };

            // Shadow + main text
            ctx.DrawText(options, watermarkText, Color.Black.WithAlpha(0.3f));
            ctx.DrawText(options, watermarkText, color);
        });
    }

    private void ApplyWatermarkTopRight(Image<Rgba32> image, string watermarkText)
    {
        if (string.IsNullOrWhiteSpace(watermarkText))
        {
            _logger.LogWarning("Watermark text is empty, skipping watermark");
            return;
        }

        try
        {
            _logger.LogInformation("Applying top-right watermark: '{Text}'", watermarkText);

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

            // Smaller font for top-right corner watermark
            var fontSize = _options.WatermarkFontSize / 2;
            var font = fontFamily.CreateFont(fontSize, FontStyle.Bold);

            // Parse color
            var colorHex = _options.WatermarkColor;
            if (!colorHex.StartsWith("#"))
            {
                colorHex = "#" + colorHex;
            }
            var color = Color.ParseHex(colorHex);

            // Measure text to position in top-right
            var textOptions = new RichTextOptions(font)
            {
                Origin = new PointF(0, 0)
            };
            var textBounds = TextMeasurer.MeasureBounds(watermarkText, textOptions);

            // Position in top-right corner with padding
            const int padding = 20;
            var x = image.Width - textBounds.Width - padding;
            var y = padding;

            var drawOptions = new RichTextOptions(font)
            {
                Origin = new PointF(x, y),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };

            image.Mutate(ctx =>
            {
                ctx.DrawText(drawOptions, watermarkText, color);
            });

            _logger.LogInformation("Top-right watermark applied successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply top-right watermark");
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

        _logger.LogInformation("Uploaded image to storage: {ObjectKey} ({Size} bytes)",
            objectKey, memoryStream.Length);
    }
}