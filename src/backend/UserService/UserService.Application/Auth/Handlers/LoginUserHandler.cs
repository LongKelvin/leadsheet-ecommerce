using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Features.Auth.Commands;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers;

public class LoginUserHandler(
    UserManager<ApplicationUser> userManager,
    ILogger<LoginUserHandler> logger) : IRequestHandler<LoginUserCommand, AuthResponse>
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly ILogger<LoginUserHandler> _logger = logger;

    public async Task<AuthResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByNameAsync(request.EmailOrUserName)
                   ?? await _userManager.FindByEmailAsync(request.EmailOrUserName);

        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            _logger.LogWarning("Login failed for {User}", request.EmailOrUserName);
            return AuthResponse.Fail("Invalid email or password.");
        }

        user.LastLoginAt = DateTime.UtcNow;
        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            _logger.LogError("Failed to update user {User} login time", user.UserName);
            return AuthResponse.Fail("Could not update user info");
        }

        return new AuthResponse
        {
            Success = true,
            User = new UserProfileResponse
            (
                 user.Id.ToString(),
                 user.Email!,
                user.UserName!,
                user.FirstName!,
                 user.LastName!,
                 user.LastName!,
                user.LastLoginAt ?? DateTime.UtcNow
            )
        };
    }

}