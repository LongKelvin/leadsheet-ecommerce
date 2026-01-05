using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using Shared.Messaging.Events;
using SheetImageProcessingService.Application.Features.ProcessSheetImage;

namespace SheetImageProcessingService.Infrastructure.Messaging;

/// <summary>
/// MassTransit consumer for FileUploadedEvent.
/// Processes uploaded leadsheet files and generates preview images.
/// </summary>
public sealed class FileUploadedEventConsumer : IConsumer<FileUploadedEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<FileUploadedEventConsumer> _logger;

    public FileUploadedEventConsumer(
        IMediator mediator,
        ILogger<FileUploadedEventConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<FileUploadedEvent> context)
    {
        var message = context.Message;

        // Only process leadsheet files
        if (!message.EntityType.Equals("leadsheet", StringComparison.OrdinalIgnoreCase) ||
            !message.Purpose.Equals("main", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogDebug(
                "Skipping FileUploadedEvent - EntityType: {EntityType}, Purpose: {Purpose}",
                message.EntityType, message.Purpose);
            return;
        }

        _logger.LogInformation(
            "Received FileUploadedEvent for leadsheet {EntityId}, File: {FileName}",
            message.EntityId, message.FileName);

        try
        {
            var command = new ProcessSheetImageCommand
            {
                LeadSheetId = message.EntityId,
                OriginalObjectKey = message.ObjectKey,
                RetryAttempt = 0
            };

            await _mediator.Send(command, context.CancellationToken);

            _logger.LogInformation(
                "Successfully processed FileUploadedEvent for leadsheet {LeadSheetId}",
                message.EntityId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing FileUploadedEvent for leadsheet {LeadSheetId}",
                message.EntityId);
            throw;
        }
    }
}
