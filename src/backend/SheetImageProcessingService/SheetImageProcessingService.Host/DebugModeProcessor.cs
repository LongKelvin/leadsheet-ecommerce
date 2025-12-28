using MediatR;

using SheetImageProcessingService.Application;
using SheetImageProcessingService.Application.Features.ProcessSheetImage;
using SheetImageProcessingService.Infrastructure;

namespace SheetImageProcessingService.Host;

/// <summary>
/// Debug mode processor that uses the EXACT same architecture as production:
/// Host → Application (MediatR) → Infrastructure (PdfProcessorService).
/// Only difference: uses local file storage instead of MinIO.
/// </summary>
public static class DebugModeProcessor
{
    /// <summary>
    /// Process a PDF file in debug mode using the same command/handler pattern as production.
    /// </summary>
    public static async Task<int> ProcessPdfAsync(string inputPdfPath, string outputFolder, string? watermarkText = null)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("+=================================================================+");
        Console.WriteLine("|  SheetImageProcessingService - Debug Mode                      |");
        Console.WriteLine("|  Using Production Architecture: Host -> Application -> Infra   |");
        Console.WriteLine("+=================================================================+");
        Console.ResetColor();
        Console.WriteLine();

        if (!File.Exists(inputPdfPath))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error: PDF file not found: {inputPdfPath}");
            Console.ResetColor();
            return 1;
        }

        Directory.CreateDirectory(outputFolder);
        var leadSheetId = Guid.NewGuid();

        Console.WriteLine($"Input PDF: {inputPdfPath}");
        Console.WriteLine($"Output: {outputFolder}");
        Console.WriteLine($"LeadSheet ID: {leadSheetId}");
        Console.WriteLine();

        try
        {
            var pdfBytes = await File.ReadAllBytesAsync(inputPdfPath);
            var mainPdfKey = $"leadsheets/{leadSheetId:D}/main/{leadSheetId:D}.pdf";
            var mainPdfPath = Path.Combine(outputFolder, mainPdfKey);
            Directory.CreateDirectory(Path.GetDirectoryName(mainPdfPath)!);
            await File.WriteAllBytesAsync(mainPdfPath, pdfBytes);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[OK] PDF uploaded: {mainPdfKey} ({pdfBytes.Length:N0} bytes)");
            Console.ResetColor();
            Console.WriteLine();

            var services = new ServiceCollection();

            // Add logging infrastructure
            services.AddLogging(builder =>
            {
                builder.AddConsole();
                builder.SetMinimumLevel(LogLevel.Information);
            });

            // Build configuration with user secrets for local development
            var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets<Program>(optional: true)
                .AddEnvironmentVariables()
                .Build();

            services.AddApplication();
            services.AddInfrastructureForDebug(configuration, outputFolder, watermarkText);

            var serviceProvider = services.BuildServiceProvider();
            var mediator = serviceProvider.GetRequiredService<IMediator>();

            var command = new ProcessSheetImageCommand
            {
                LeadSheetId = leadSheetId,
                OriginalObjectKey = mainPdfKey
            };

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Processing via MediatR...");
            Console.ResetColor();
            Console.WriteLine();

            var result = await mediator.Send(command);

            if (!result.IsSuccess)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Failed: {result.ErrorMessage}");
                Console.ResetColor();
                return 1;
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("+=================================================================+");
            Console.WriteLine("|  Processing Complete!                                          |");
            Console.WriteLine("+=================================================================+");
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine($"Thumbnail: {result.ThumbnailKey}");
            Console.WriteLine($"Previews: {result.PreviewKeys.Count} pages");
            for (int i = 0; i < result.PreviewKeys.Count; i++)
            {
                Console.WriteLine($"   {i + 1}. {result.PreviewKeys[i]}");
            }
            Console.WriteLine();
            Console.WriteLine($"Location: {outputFolder}");
            Console.WriteLine();

            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Processing Failed!");
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            Console.ResetColor();
            return 1;
        }
    }
}

internal static class DebugInfrastructureExtensions
{
    public static IServiceCollection AddInfrastructureForDebug(
        this IServiceCollection services,
        IConfiguration configuration,
        string outputFolder,
        string? watermarkText)
    {
        services.AddInfrastructure(configuration);
        services.AddSingleton<Shared.Storage.Abstractions.IObjectStorage>(
            sp => new LocalFileStorageAdapter(outputFolder, sp.GetRequiredService<ILogger<LocalFileStorageAdapter>>()));

        if (!string.IsNullOrEmpty(watermarkText))
        {
            services.Configure<SheetImageProcessingService.Infrastructure.Configuration.ProcessingOptions>(options =>
            {
                options.WatermarkText = watermarkText;
            });
        }

        return services;
    }
}

internal class LocalFileStorageAdapter : Shared.Storage.Abstractions.IObjectStorage
{
    private readonly string _baseFolder;
    private readonly ILogger<LocalFileStorageAdapter> _logger;

    public LocalFileStorageAdapter(string baseFolder, ILogger<LocalFileStorageAdapter> logger)
    {
        _baseFolder = baseFolder;
        _logger = logger;
    }

    public async Task UploadStreamAsync(string bucketName, string objectKey, Stream data, string contentType,
        IDictionary<string, string>? metadata = null, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_baseFolder, objectKey);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var fileStream = File.Create(fullPath);
        await data.CopyToAsync(fileStream, ct);
        _logger.LogInformation("Saved: {ObjectKey}", objectKey);
    }

    public async Task<Stream> DownloadObjectAsync(string bucketName, string objectKey, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_baseFolder, objectKey);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"File not found: {objectKey}", fullPath);
        var bytes = await File.ReadAllBytesAsync(fullPath, ct);
        _logger.LogInformation("Loaded: {ObjectKey}", objectKey);
        return new MemoryStream(bytes);
    }

    public Task DeleteObjectAsync(string bucketName, string objectKey, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_baseFolder, objectKey);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }

    public Task<string> GetPresignedPutUrlAsync(string bucket, string key, TimeSpan expires,
        IDictionary<string, string>? metadata = null, CancellationToken ct = default)
    {
        return Task.FromResult($"file://{Path.Combine(_baseFolder, key)}");
    }

    public Task<string> GetPresignedGetUrlAsync(string bucket, string key, TimeSpan expires, CancellationToken ct = default)
    {
        return Task.FromResult($"file://{Path.Combine(_baseFolder, key)}");
    }

    public Task<Shared.Storage.Abstractions.ObjectInfo> GetObjectInfoAsync(string bucket, string key, CancellationToken ct = default)
    {
        var fileInfo = new FileInfo(Path.Combine(_baseFolder, key));
        return Task.FromResult(new Shared.Storage.Abstractions.ObjectInfo(
            Etag: fileInfo.LastWriteTimeUtc.Ticks.ToString(),
            Size: fileInfo.Length,
            LastModified: fileInfo.LastWriteTimeUtc,
            ContentType: "application/octet-stream"
        ));
    }

    public Task<bool> ObjectExistsAsync(string bucket, string key, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_baseFolder, key);
        return Task.FromResult(File.Exists(fullPath));
    }
}