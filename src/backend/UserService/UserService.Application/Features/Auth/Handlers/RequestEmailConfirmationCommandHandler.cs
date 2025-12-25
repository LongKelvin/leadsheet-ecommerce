using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UserService.Application.Common.Constants;
using UserService.Application.Common.Models;
using UserService.Application.Common.Models.Email;
using UserService.Application.Events;
using UserService.Application.Features.Auth.Commands;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Auth.Handlers
{
    /// <summary>
    /// Handler for requesting email confirmation to be sent to a user.
    /// Publishes an event to trigger email sending asynchronously.
    /// </summary>
    public class RequestEmailConfirmationCommandHandler(
        UserManager<ApplicationUser> userManager,
        IMessagePublisher messagePublisher,
        IOptions<EmailFrontendOptions> emailFrontendOptions,
        ILogger<RequestEmailConfirmationCommandHandler> logger) : IRequestHandler<RequestEmailConfirmationCommand, Result<bool>>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IMessagePublisher _messagePublisher = messagePublisher;
        private readonly IOptions<EmailFrontendOptions> _emailFrontendOptions = emailFrontendOptions;
        private readonly ILogger<RequestEmailConfirmationCommandHandler> _logger = logger;

        public async Task<Result<bool>> Handle(RequestEmailConfirmationCommand request, CancellationToken cancellationToken)
        {
            // Find the user
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user == null)
            {
                _logger.LogWarning("Email confirmation requested for non-existent user {UserId}", request.UserId);
                return Result<bool>.Failure("User not found", UserErrorCodes.USER_NOT_FOUND);
            }

            // Check if user is already confirmed
            if (user.EmailConfirmed)
            {
                _logger.LogInformation("Email confirmation requested for already confirmed user {UserId}", request.UserId);
                return Result<bool>.Success(true, "Email is already confirmed");
            }

            // Use provided email or user's current email
            var emailToConfirm = !string.IsNullOrEmpty(request.Email) ? request.Email : user.Email;
            if (string.IsNullOrEmpty(emailToConfirm))
            {
                _logger.LogWarning("No email address available for user {UserId}", request.UserId);
                return Result<bool>.Failure("No email address found for user", UserErrorCodes.INVALID_OPERATION);
            }

            try
            {
                // Generate new confirmation token
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                
                // Build confirmation URL using UriBuilder for proper URL construction
                var baseUrl = _emailFrontendOptions.Value.ConfirmationUrl;
                var uriBuilder = new UriBuilder(baseUrl);
                
                // Ensure the path ends with /confirm-email
                if (!uriBuilder.Path.EndsWith("/confirm-email", StringComparison.OrdinalIgnoreCase))
                {
                    uriBuilder.Path = uriBuilder.Path.TrimEnd('/') + "/confirm-email";
                }
                
                // Build query string with proper URL encoding for all parameters
                var userId = System.Net.WebUtility.UrlEncode(user.Id.ToString());
                var encodedToken = System.Net.WebUtility.UrlEncode(token);
                uriBuilder.Query = $"userId={userId}&token={encodedToken}";
                
                var confirmationLink = uriBuilder.ToString();

                // Publish email confirmation request event
                var emailConfirmationEvent = new UserEmailConfirmationRequestedIntegrationEvent
                {
                    UserId = user.Id,
                    Email = emailToConfirm,
                    UserName = user.UserName!,
                    ConfirmationToken = token,
                    ConfirmationUrl = confirmationLink,
                    RequestedAt = DateTime.UtcNow,
                    RetryCount = 0
                };

                await _messagePublisher.PublishAsync(emailConfirmationEvent);
                
                _logger.LogInformation("Email confirmation request published for user {UserId} to email {Email}", 
                    user.Id, emailToConfirm);

                return Result<bool>.Success(true, "Email confirmation request has been queued for processing");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish email confirmation request for user {UserId}", request.UserId);
                return Result<bool>.Failure("Failed to queue email confirmation request", UserErrorCodes.UNEXPECTED_ERROR);
            }
        }
    }
}