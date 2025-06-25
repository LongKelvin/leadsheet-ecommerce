// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UserService.Application.Common.Models;
using UserService.Application.Common.Models.Email;
using UserService.Application.Features.Auth.Commands;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Auth.Handlers
{
    public class RequestPasswordResetCommandHandler(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IOptions<EmailFrontendOptions> options,
        ILogger<RequestPasswordResetCommandHandler> logger) : IRequestHandler<RequestPasswordResetCommand, Result>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IEmailService _emailService = emailService;
        private readonly IOptions<EmailFrontendOptions> _options = options;
        private readonly ILogger<RequestPasswordResetCommandHandler> _logger = logger;

        public async Task<Result> Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null || !await _userManager.IsEmailConfirmedAsync(user))
            {
                // Don't reveal that the user does not exist or is not confirmed to prevent user enumeration
                _logger.LogInformation("Password reset requested for non-existent or unconfirmed email: {Email}. Responding as if successful.", request.Email);
                return Result.Success(); // Still return success to prevent user enumeration
            }

            try
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                var resetLink = $"{_options.Value.ResetPasswordUrl}/reset-password?userId={user.Id}&token={System.Net.WebUtility.UrlEncode(token)}";
                await _emailService.SendPasswordResetEmailAsync(user.Email!, user.UserName!, resetLink);
                _logger.LogInformation("Password reset email sent to {Email}", request.Email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset email for user {UserId}", user.Id);
                // Don't fail the operation to the client, but log issue
            }

            return Result.Success();
        }
    }
}