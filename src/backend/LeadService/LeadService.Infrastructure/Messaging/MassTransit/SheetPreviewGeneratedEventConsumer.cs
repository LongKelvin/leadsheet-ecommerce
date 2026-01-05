using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// MassTransit consumer for SheetPreviewGeneratedEvent from SheetImageProcessingService.
/// Processes thumbnail and preview URL updates for leadsheets after image processing completes.
/// NOTE: Currently using application's SheetPreviewGeneratedEvent until Shared.Messaging is updated.
/// </summary>
public sealed class SheetPreviewGeneratedEventConsumer : IConsumer<SheetPreviewGeneratedEvent>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SheetPreviewGeneratedEventConsumer> _logger;

    public SheetPreviewGeneratedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<SheetPreviewGeneratedEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SheetPreviewGeneratedEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received SheetPreviewGeneratedEvent: LeadsheetId={LeadsheetId}, ThumbnailKey={ThumbnailKey}, PreviewKeyCount={PreviewKeyCount}",
            message.LeadSheetId, message.ThumbnailKey, message.PreviewKeys?.Count ?? 0);

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<SheetPreviewGeneratedEventHandler>();
            await handler.HandleAsync(message);

            _logger.LogInformation(
                "Successfully processed SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}",
                message.LeadSheetId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}",
                message.LeadSheetId);
            throw;
        }
    }
}
