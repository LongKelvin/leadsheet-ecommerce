using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Shared.Messaging.Events;
using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;
using LeadService.Application.Constants;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// MassTransit consumer for FileUploadedEvent from FileStorageService.
/// Processes uploaded leadsheet files.
/// </summary>
public sealed class FileUploadedEventConsumer : IConsumer<FileUploadedEvent>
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

        _logger.LogDebug(
            "Received FileUploadedEvent: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}",
            message.FileId, message.EntityType, message.Purpose);

        // Filter for leadsheet-related files only using constants
        if (!IsLeadSheetRelatedFile(message))
        {
            _logger.LogDebug(
                "Ignoring non-leadsheet file: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}",
                message.FileId, message.EntityType, message.Purpose);
            return;
        }

        try
        {
            // Map to application integration event (LeadService uses its own local types)
            var integrationEvent = new FileUploadedIntegrationEvent
            {
                EventType = "FileUploadedEvent",
                FileId = message.FileId,
                EntityId = message.EntityId,
                EntityType = message.EntityType,
                FileName = message.FileName,
                ContentType = message.ContentType,
                FileSize = message.FileSize,
                ObjectKey = message.ObjectKey,
                Purpose = message.Purpose,
                OwnerId = message.UploadedBy,
                UploadedAt = message.UploadedAt,
                PublicUrl = message.ObjectKey // Use ObjectKey as placeholder
            };

            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
            await handler.HandleAsync(integrationEvent);

            _logger.LogInformation(
                "Successfully processed leadsheet file upload event for file {FileId} with purpose {Purpose}",
                message.FileId, message.Purpose);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing FileUploadedEvent for file {FileId}", message.FileId);
            throw;
        }
    }

    private static bool IsLeadSheetRelatedFile(FileUploadedEvent @event)
    {
        return FileConstants.ServiceBoundaries.ShouldProcessInLeadService(@event.EntityType, @event.Purpose) &&
               @event.UploadedBy != Guid.Empty;
    }
}
