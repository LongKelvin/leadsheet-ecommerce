using FileDeliveryService.Application.Services;
using FileDeliveryService.Domain.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FileDeliveryService.Application.Handlers;

/// <summary>
/// Handler for validating and processing download requests.
/// </summary>
public sealed class DownloadRequestHandler
{
    private readonly IFileDeliveryRepository _deliveryRepository;
    private readonly IStorageUrlService _storageUrlService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DownloadRequestHandler> _logger;

    public DownloadRequestHandler(
        IFileDeliveryRepository deliveryRepository,
        IStorageUrlService storageUrlService,
        IConfiguration configuration,
        ILogger<DownloadRequestHandler> logger)
    {
        _deliveryRepository = deliveryRepository;
        _storageUrlService = storageUrlService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Processes a download request and returns a presigned URL for redirect.
    /// </summary>
    public async Task<DownloadResult> ProcessDownloadAsync(
        Guid orderId,
        string token,
        string? authenticatedUserEmail,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing download request for Order {OrderId}",
            orderId);

        // Find delivery by order and token
        var delivery = await _deliveryRepository.GetByOrderIdAndTokenAsync(orderId, token, cancellationToken);

        if (delivery == null)
        {
            _logger.LogWarning(
                "Download request failed: Delivery not found for Order {OrderId}",
                orderId);
            return DownloadResult.NotFound("Delivery not found");
        }

        // Check if delivery is accessible
        if (!delivery.IsAccessible())
        {
            _logger.LogWarning(
                "Download request failed: Delivery {DeliveryId} is not accessible (Status: {Status})",
                delivery.Id, delivery.Status);
            return DownloadResult.Expired("Download link has expired or been revoked");
        }

        // Optional: Validate email if user is authenticated
        if (!string.IsNullOrEmpty(authenticatedUserEmail) &&
            !delivery.BuyerEmail.Equals(authenticatedUserEmail, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "Download request failed: Email mismatch for Delivery {DeliveryId}. Expected {ExpectedEmail}, got {ActualEmail}",
                delivery.Id, delivery.BuyerEmail, authenticatedUserEmail);
            return DownloadResult.Unauthorized("Email does not match purchase email");
        }

        // Check if file exists
        if (string.IsNullOrEmpty(delivery.StorageObjectKey))
        {
            _logger.LogError(
                "Download request failed: No storage object key for Delivery {DeliveryId}",
                delivery.Id);
            return DownloadResult.NotFound("File not available");
        }

        // Generate short-lived presigned URL for redirect
        var redirectTtlMinutes = GetRedirectTtlMinutes();
        var presignedUrl = await _storageUrlService.GeneratePresignedDownloadUrlAsync(
            delivery.StorageObjectKey,
            TimeSpan.FromMinutes(redirectTtlMinutes),
            cancellationToken);

        // Record download
        delivery.RecordDownload();
        await _deliveryRepository.UpdateAsync(delivery, cancellationToken);
        await _deliveryRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Download processed for Delivery {DeliveryId}, LeadSheet {LeadSheetId}. Download count: {DownloadCount}",
            delivery.Id, delivery.LeadSheetId, delivery.DownloadCount);

        return DownloadResult.Success(presignedUrl, delivery.LeadSheetTitle);
    }

    private int GetRedirectTtlMinutes()
    {
        var minutesKey = _configuration["Delivery:RedirectTtlMinutes"];
        if (!string.IsNullOrEmpty(minutesKey))
        {
            var minutesValue = _configuration[minutesKey] ?? minutesKey;
            if (int.TryParse(minutesValue, out var minutes))
            {
                return minutes;
            }
        }
        return 5; // Default 5 minutes
    }
}

/// <summary>
/// Result of a download request.
/// </summary>
public sealed class DownloadResult
{
    public bool IsSuccess { get; private set; }
    public string? RedirectUrl { get; private set; }
    public string? FileName { get; private set; }
    public string? Error { get; private set; }
    public DownloadErrorType ErrorType { get; private set; }

    public static DownloadResult Success(string redirectUrl, string fileName) => new()
    {
        IsSuccess = true,
        RedirectUrl = redirectUrl,
        FileName = fileName,
        ErrorType = DownloadErrorType.None
    };

    public static DownloadResult NotFound(string error) => new()
    {
        IsSuccess = false,
        Error = error,
        ErrorType = DownloadErrorType.NotFound
    };

    public static DownloadResult Expired(string error) => new()
    {
        IsSuccess = false,
        Error = error,
        ErrorType = DownloadErrorType.Expired
    };

    public static DownloadResult Unauthorized(string error) => new()
    {
        IsSuccess = false,
        Error = error,
        ErrorType = DownloadErrorType.Unauthorized
    };
}

/// <summary>
/// Type of download error.
/// </summary>
public enum DownloadErrorType
{
    None,
    NotFound,
    Expired,
    Unauthorized
}
