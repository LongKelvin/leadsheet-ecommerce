// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Auth.Handlers
{
    public class ConfirmEmailCommandHandler(UserManager<ApplicationUser> userManager, ILogger<ConfirmEmailCommandHandler> logger) : IRequestHandler<ConfirmEmailCommand, Result>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly ILogger<ConfirmEmailCommandHandler> _logger = logger;

        public async Task<Result> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user == null)
            {
                _logger.LogWarning("Email confirmation attempt for non-existent user ID: {UserId}", request.UserId);
                return Result.Failure("User not found.", "USER_NOT_FOUND");
            }

            var result = await _userManager.ConfirmEmailAsync(user, request.Token);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning("Email confirmation failed for user {UserId}: {Errors}", request.UserId, errors);
                return Result.Failure(errors, "EMAIL_CONFIRMATION_FAILED");
            }

            _logger.LogInformation("Email confirmed successfully for user {UserId}", request.UserId);
            return Result.Success();
        }
    }
}
