// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

using UserService.Application.Features.Auth.Commands;
using UserService.Application.Helpers;
using UserService.Application.Interfaces;
using UserService.Contracts.Auth;
using UserService.Contracts.Auth.Email;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers
{
    public class RequestPasswordResetHandler(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IOptions<EmailFrontendOptions> frontendOptions) : IRequestHandler<RequestPasswordResetCommand, AuthResponse<string>>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IEmailService _emailService = emailService;
        private readonly string _resetPasswordUrl = frontendOptions.Value.ResetPasswordUrl;

        public async Task<AuthResponse<string>> Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
        {
            if (!ValidationHelpers.IsValidEmail(request.Email))
                return AuthResponse<string>.Fail("InvalidEmail", "Email format is invalid");

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user is null)
                return AuthResponse<string>.Ok("If the email exists, reset instructions were sent.");

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetUrl = $"{_resetPasswordUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";
            await _emailService.SendPasswordResetEmailAsync(user.Email!, user.DisplayName!, resetUrl);

            return AuthResponse<string>.Ok(ValidationHelpers.MaskEmail(user.Email!));
        }
    }
}
