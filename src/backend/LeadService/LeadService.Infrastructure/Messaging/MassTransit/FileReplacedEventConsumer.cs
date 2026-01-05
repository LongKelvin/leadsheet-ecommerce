using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Shared.Messaging.Events;
using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;
using LeadService.Application.Constants;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// MassTransit consumer for FileReplacedEvent from FileStorageService.
/// Processes file replacement events for leadsheets.
/// </summary>
public sealed class FileReplacedEventConsumer : IConsumer<FileReplacedEvent>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FileReplacedEventConsumer> _logger;

    public FileReplacedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<FileReplacedEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<FileReplacedEvent> context)
    {
        var message = context.Message;

        _logger.LogDebug(
            "Received FileReplacedEvent: OldFileId={OldFileId}, NewFileId={NewFileId}, EntityType={EntityType}",
            message.OldFileId, message.NewFileId, message.EntityType);

        // Filter for leadsheet-related file replacements only
        if (!IsLeadSheetRelatedFile(message))
        {
            _logger.LogDebug(
                "Ignoring non-leadsheet file replacement: OldFileId={OldFileId}, NewFileId={NewFileId}, EntityType={EntityType}",
                message.OldFileId, message.NewFileId, message.EntityType);
            return;
        }

        try
        {
            // Map to application integration event (LeadService uses its own local types)
            var integrationEvent = new FileReplacedIntegrationEvent
            {
                EventType = "FileReplaced",
                OldFileId = message.OldFileId,
                NewFileId = message.NewFileId,
                EntityId = message.EntityId,
                EntityType = message.EntityType,
                NewObjectKey = message.NewObjectKey,
                OldObjectKey = message.OldObjectKey,
                Purpose = string.Empty, // Not in Shared.Messaging FileReplacedEvent
                ReplacedAt = message.ReplacedAt
            };

            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<FileReplacedIntegrationEventHandler>();
            await handler.HandleAsync(integrationEvent);

            _logger.LogInformation(
                "Successfully processed leadsheet file replacement event: OldFileId={OldFileId} -> NewFileId={NewFileId}",
                message.OldFileId, message.NewFileId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing FileReplacedEvent: OldFileId={OldFileId}, NewFileId={NewFileId}",
                message.OldFileId, message.NewFileId);
            throw;
        }
    }

    private static bool IsLeadSheetRelatedFile(FileReplacedEvent @event)
    {
        return FileConstants.ServiceBoundaries.ShouldProcessInLeadService(@event.EntityType, string.Empty);
    }
}
