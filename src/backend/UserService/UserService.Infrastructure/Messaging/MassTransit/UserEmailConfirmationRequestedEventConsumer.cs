using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UserService.Application.Events;
using UserService.Application.Events.Handlers;

namespace UserService.Infrastructure.Messaging.MassTransit;

/// <summary>
/// MassTransit consumer for UserEmailConfirmationRequestedIntegrationEvent (internal application event).
/// Processes email confirmation requests from within UserService.
/// </summary>
public class UserEmailConfirmationRequestedEventConsumer : IConsumer<UserEmailConfirmationRequestedIntegrationEvent>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<UserEmailConfirmationRequestedEventConsumer> _logger;

    public UserEmailConfirmationRequestedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<UserEmailConfirmationRequestedEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UserEmailConfirmationRequestedIntegrationEvent> context)
    {
        var message = context.Message;

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<UserEmailConfirmationRequestedEventHandler>();
            await handler.HandleAsync(message);

            _logger.LogInformation(
                "Successfully processed email confirmation request for user {UserId}",
                message.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing email confirmation request for user {UserId}",
                message.UserId);
            throw;
        }
    }
}
