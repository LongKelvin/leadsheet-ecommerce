using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Messaging.Events;
using UserService.Application.Events;
using UserService.Application.Events.Handlers;

namespace UserService.Infrastructure.Messaging.MassTransit;

/// <summary>
/// MassTransit consumer for FileUploadedEvent from Shared.Messaging.
/// Filters and processes user-related file uploads (avatars, profile images).
/// </summary>
public class FileUploadedEventConsumer : IConsumer<FileUploadedEvent>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FileUploadedEventConsumer> _logger;

    public FileUploadedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<FileUploadedEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<FileUploadedEvent> context)
    {
        var message = context.Message;

        // Filter: only process user-related files
        if (!IsUserRelatedFile(message))
        {
            _logger.LogDebug("Skipping non-user file: EntityType={EntityType}, Purpose={Purpose}",
                message.EntityType, message.Purpose);
            return;
        }

        try
        {
            // Map to application integration event (minimal properties)
            var integrationEvent = new FileUploadedIntegrationEvent
            {
                FileId = message.FileId,
                EntityId = message.EntityId,
                EntityType = message.EntityType,
                ObjectKey = message.ObjectKey,
                Purpose = message.Purpose,
                OwnerId = message.UploadedBy,
                UploadedAt = message.UploadedAt
            };

            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
            await handler.HandleAsync(integrationEvent);

            _logger.LogInformation(
                "Successfully processed user file upload event for file {FileId} with purpose {Purpose}",
                message.FileId, message.Purpose);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing user file upload event for file {FileId}",
                message.FileId);
            throw;
        }
    }

    private static bool IsUserRelatedFile(FileUploadedEvent message)
    {
        return message.EntityType?.Equals("users", StringComparison.OrdinalIgnoreCase) == true &&
               (message.Purpose?.Equals("avatar", StringComparison.OrdinalIgnoreCase) == true ||
                message.Purpose?.Equals("profile", StringComparison.OrdinalIgnoreCase) == true);
    }
}
