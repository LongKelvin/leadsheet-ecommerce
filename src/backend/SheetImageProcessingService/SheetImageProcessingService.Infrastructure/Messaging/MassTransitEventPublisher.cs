using MassTransit;
using Microsoft.Extensions.Logging;
using SheetImageProcessingService.Application.Interfaces;

namespace SheetImageProcessingService.Infrastructure.Messaging;

/// <summary>
/// MassTransit-based event publisher for integration events.
/// Replaces direct RabbitMQ client usage.
/// </summary>
public sealed class MassTransitEventPublisher : IEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<MassTransitEventPublisher> _logger;

    public MassTransitEventPublisher(
        IPublishEndpoint publishEndpoint,
        ILogger<MassTransitEventPublisher> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        try
        {
            await _publishEndpoint.Publish(@event, cancellationToken);
            
            _logger.LogInformation(
                "Published event {EventType} via MassTransit",
                typeof(TEvent).Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType}", typeof(TEvent).Name);
            throw;
        }
    }
}
