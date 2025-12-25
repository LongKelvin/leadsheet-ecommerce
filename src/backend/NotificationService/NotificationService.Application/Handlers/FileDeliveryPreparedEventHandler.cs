using System.Text.Json;
using NotificationService.Application.IntegrationEvents;
using NotificationService.Application.Services;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Domain.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace NotificationService.Application.Handlers;

/// <summary>
/// Handler for FileDeliveryPrepared integration events.
/// Sends transactional email with download links.
/// </summary>
public sealed class FileDeliveryPreparedEventHandler
{
    private readonly IEmailNotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileDeliveryPreparedEventHandler> _logger;

    public FileDeliveryPreparedEventHandler(
        IEmailNotificationRepository notificationRepository,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<FileDeliveryPreparedEventHandler> logger)
    {
        _notificationRepository = notificationRepository;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task HandleAsync(FileDeliveryPreparedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing FileDeliveryPrepared event for Order {OrderId}, Email {BuyerEmail}",
            @event.OrderId, @event.BuyerEmail);

        // Validate email address - skip if empty/null
        if (string.IsNullOrWhiteSpace(@event.BuyerEmail))
        {
            _logger.LogWarning(
                "Skipping email notification for Order {OrderId} - no buyer email address provided",
                @event.OrderId);
            return;
        }

        // Build download links with base URL
        var baseDownloadUrl = GetBaseDownloadUrl();
        var downloadItems = @event.DeliveryItems.Select(item => new DownloadEmailItem
        {
            Title = item.Title,
            DownloadUrl = $"{baseDownloadUrl}/api/downloads/order/{@event.OrderId}/{item.Token}",
            ExpiresAt = item.ExpiresAt.ToString("MMMM dd, yyyy 'at' h:mm tt 'UTC'")
        }).ToList();

        // Calculate expiration info (use first item as reference)
        var expiresAt = @event.DeliveryItems.FirstOrDefault()?.ExpiresAt ?? DateTime.UtcNow.AddHours(48);
        var hoursUntilExpiry = (int)(expiresAt - DateTime.UtcNow).TotalHours;

        // Build template data
        var templateData = new OrderDigitalDeliveryTemplateData
        {
            BuyerName = @event.BuyerName ?? "Customer",
            OrderId = @event.OrderId.ToString(),
            Items = downloadItems,
            ExpirationHours = hoursUntilExpiry,
            SupportEmail = GetSupportEmail()
        };

        var subject = "Your LeadSheet purchase is ready - Download now";
        var templateId = "order-digital-delivery";

        // Create notification record
        var notification = EmailNotification.Create(
            recipientEmail: @event.BuyerEmail,
            recipientName: @event.BuyerName,
            subject: subject,
            emailType: EmailType.OrderDigitalDelivery,
            templateId: templateId,
            templateData: JsonSerializer.Serialize(templateData),
            orderId: @event.OrderId);

        await _notificationRepository.AddAsync(notification, cancellationToken);

        try
        {
            // Send email
            var result = await _emailService.SendTemplateEmailAsync(
                @event.BuyerEmail,
                @event.BuyerName,
                subject,
                templateId,
                templateData,
                cancellationToken);

            if (result.Success)
            {
                notification.MarkAsSent(result.MessageId);
                _logger.LogInformation(
                    "Digital delivery email sent for Order {OrderId} to {BuyerEmail}",
                    @event.OrderId, @event.BuyerEmail);
            }
            else
            {
                notification.MarkAsFailed(result.ErrorMessage ?? "Unknown error");
                _logger.LogError(
                    "Failed to send digital delivery email for Order {OrderId}: {Error}",
                    @event.OrderId, result.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            notification.MarkAsFailed(ex.Message);
            _logger.LogError(ex,
                "Exception sending digital delivery email for Order {OrderId}",
                @event.OrderId);
        }

        // No need to call UpdateAsync - entity is already tracked by EF after AddAsync
        await _notificationRepository.SaveChangesAsync(cancellationToken);
    }

    private string GetBaseDownloadUrl()
    {
        var urlKey = _configuration["Email:BaseDownloadUrl"];
        if (!string.IsNullOrEmpty(urlKey))
        {
            var url = _configuration[urlKey] ?? urlKey;
            if (!string.IsNullOrEmpty(url))
                return url.TrimEnd('/');
        }
        return "http://localhost:5142"; // Default to FileDeliveryService port
    }

    private string GetSupportEmail()
    {
        var emailKey = _configuration["Email:SupportEmail"];
        if (!string.IsNullOrEmpty(emailKey))
        {
            return _configuration[emailKey] ?? emailKey;
        }
        return "support@leadsheets.com";
    }
}

/// <summary>
/// Template data for order digital delivery email.
/// </summary>
public sealed class OrderDigitalDeliveryTemplateData
{
    public string BuyerName { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public List<DownloadEmailItem> Items { get; set; } = new();
    public int ExpirationHours { get; set; }
    public string SupportEmail { get; set; } = string.Empty;
}

/// <summary>
/// Download item for email template.
/// </summary>
public sealed class DownloadEmailItem
{
    public string Title { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string ExpiresAt { get; set; } = string.Empty;
}
