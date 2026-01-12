using MassTransit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using UserService.Application.Events;
using UserService.Application.Events.Handlers;

namespace UserService.Infrastructure.Messaging.Consumers;

/// <summary>
/// MassTransit consumer for file uploaded events from FileStorageService.
/// Replaces both FileUploadedEventConsumer (RabbitMQ) and ServiceBusFileUploadedConsumer (Azure Service Bus).
/// Only processes user-related files (profile pictures, avatars).
/// </summary>
public class FileUploadedConsumer : IConsumer<FileUploadedIntegrationEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FileUploadedConsumer> _logger;

    public FileUploadedConsumer(
        IServiceScopeFactory scopeFactory,
        ILogger<FileUploadedConsumer> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task Consume(ConsumeContext<FileUploadedIntegrationEvent> context)
    {
        var message = context.Message;

        // Filter: only process user-related files
        if (!IsUserRelatedFile(message))
        {
            _logger.LogDebug(
                "Ignoring non-user file upload: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}",
                message.FileId, message.EntityType, message.Purpose);

            // Not an error - just not relevant to this service
            return;
        }

        _logger.LogInformation(
            "Processing file upload for user {UserId}, FileId: {FileId}, Purpose: {Purpose}, EntityType: {EntityType}",
            message.UserId, message.FileId, message.Purpose, message.EntityType);

        using var scope = _scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();

        try
        {
            await handler.HandleAsync(message);

            _logger.LogInformation(
                "Successfully processed file upload for user {UserId}, FileId: {FileId}",
                message.UserId, message.FileId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing file upload for user {UserId}, FileId: {FileId}. MassTransit will handle retry.",
                message.UserId, message.FileId);

            // Re-throw to let MassTransit handle retry/dead-letter logic
            throw;
        }
    }

    /// <summary>
    /// Determines if a file upload event is relevant to UserService.
    /// </summary>
    private static bool IsUserRelatedFile(FileUploadedIntegrationEvent evt)
    {
        // Check entity type
        if (evt.EntityType?.Equals("user", StringComparison.OrdinalIgnoreCase) == true)
        {
            return true;
        }

        // Check purpose (for backwards compatibility)
        if (evt.Purpose?.Equals("avatar", StringComparison.OrdinalIgnoreCase) == true ||
            evt.Purpose?.Equals("profile-picture", StringComparison.OrdinalIgnoreCase) == true)
        {
            return true;
        }

        return false;
    }
}
