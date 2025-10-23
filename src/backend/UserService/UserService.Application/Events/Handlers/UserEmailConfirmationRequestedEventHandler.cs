using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UserService.Application.Common.Models.Email;
using UserService.Application.Interfaces;

namespace UserService.Application.Events.Handlers
{
    /// <summary>
    /// Handles the UserEmailConfirmationRequestedIntegrationEvent by sending the confirmation email.
    /// This is a local handler that processes events published within the same service.
    /// </summary>
    public class UserEmailConfirmationRequestedEventHandler
    {
        private readonly IEmailService _emailService;
        private readonly ILogger<UserEmailConfirmationRequestedEventHandler> _logger;

        public UserEmailConfirmationRequestedEventHandler(
            IEmailService emailService,
            ILogger<UserEmailConfirmationRequestedEventHandler> logger)
        {
            _emailService = emailService;
            _logger = logger;
        }

        public async Task HandleAsync(UserEmailConfirmationRequestedIntegrationEvent eventData, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Processing email confirmation request for user {UserId} (retry count: {RetryCount})", 
                eventData.UserId, eventData.RetryCount);

            try
            {
                await _emailService.SendVerificationEmailAsync(
                    eventData.Email, 
                    eventData.UserName, 
                    eventData.ConfirmationUrl);

                _logger.LogInformation("Email confirmation sent successfully to {Email} for user {UserId}", 
                    eventData.Email, eventData.UserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email confirmation to {Email} for user {UserId} (retry count: {RetryCount})", 
                    eventData.Email, eventData.UserId, eventData.RetryCount);
                
                // Re-throw the exception to trigger retry mechanism in the consumer
                throw;
            }
        }
    }
}