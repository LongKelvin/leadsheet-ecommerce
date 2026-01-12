using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UserService.Application.Events;
using UserService.Application.Events.Handlers;

namespace UserService.Infrastructure.Messaging.Consumers;

/// <summary>
/// MassTransit consumer for email confirmation events.
/// Replaces both EmailConfirmationEventConsumer (RabbitMQ) and ServiceBusEmailConfirmationConsumer (Azure Service Bus).
/// MassTransit handles retry logic, dead-lettering, and transport differences automatically.
/// </summary>
public class EmailConfirmationConsumer : IConsumer<UserEmailConfirmationRequestedIntegrationEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailConfirmationConsumer> _logger;

    public EmailConfirmationConsumer(
        IServiceScopeFactory scopeFactory,
        ILogger<EmailConfirmationConsumer> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task Consume(ConsumeContext<UserEmailConfirmationRequestedIntegrationEvent> context)
    {
        var message = context.Message;
        
        _logger.LogInformation(
            "Processing email confirmation request for user {UserId}, Email: {Email}, RetryCount: {RetryCount}",
            message.UserId, message.Email, message.RetryCount);

        // Create scope for scoped dependencies (DbContext, repositories, etc.)
        using var scope = _scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<UserEmailConfirmationRequestedEventHandler>();

        try
        {
            // Delegate to application layer handler (keeps business logic separate)
            await handler.HandleAsync(message);
            
            _logger.LogInformation(
                "Successfully processed email confirmation for user {UserId}",
                message.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing email confirmation for user {UserId}. MassTransit will handle retry.",
                message.UserId);
            
            // Re-throw to let MassTransit handle retry/dead-letter logic
            throw;
        }
    }
}
