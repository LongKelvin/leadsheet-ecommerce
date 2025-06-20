// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Features.Auth.Commands;
using UserService.Application.Interfaces;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers
{
    public class UpdateUserProfileHandler(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        ILogger<UpdateUserProfileHandler> logger)
        : IRequestHandler<UpdateUserProfileCommand, AuthResponse>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IEmailService _emailService = emailService;
        private readonly ILogger<UpdateUserProfileHandler> _logger = logger;

        public async Task<AuthResponse> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrEmpty(request.UserId))
            {
                _logger.LogWarning("Update user profile failed: Invalid request or UserId");
                throw new ArgumentException("Request or UserId cannot be null or empty");
            }

            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
            {
                _logger.LogWarning("Update user profile failed for UserId {UserId}: User not found", request.UserId);
                return new AuthResponse { Success = false, Errors = ["User not found"] };
            }

            var emailChanged = user.Email != request.Email;
            var oldEmail = user.Email;

            user.Email = request.Email;
            user.UserName = request.Username;
            user.DisplayName = request.DisplayName;
            user.PhoneNumber = request.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Update user profile failed for UserId {UserId}: {Errors}", request.UserId, string.Join(", ", result.Errors.Select(e => e.Description)));
                return AuthResponse.Fail(result.Errors.Select(e => e.Description).ToList());
            }

            if (emailChanged)
            {
                try
                {
                    await _emailService.SendEmailAsync(oldEmail!, "Email Changed", $"Your email has been updated to {request.Email}.");
                    await _emailService.SendEmailAsync(request.Email, "Email Change Confirmation", "Your email has been successfully updated.");
                    _logger.LogInformation("Email change notifications sent for UserId {UserId}", request.UserId);
                }
                catch (Exception ex)
                {
                    _logger.LogError("Failed to send email notifications for UserId {UserId}: {Error}", request.UserId, ex.Message);
                }
            }

            _logger.LogInformation("Successfully updated profile for UserId {UserId}", request.UserId);
            return AuthResponse.Ok($"Successfully updated profile for UserId {request.UserId}");
        }
    }
}