using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Auth.Commands;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers;

public class LoginUserHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<LoginUserHandler> logger) : IRequestHandler<LoginUserCommand, AuthResponse>
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly ILogger<LoginUserHandler> _logger = logger;

    public async Task<AuthResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByNameAsync(request.Email)
                   ?? await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            _logger.LogWarning("Login attempt failed for email {Email}: User not found", request.Email);
            throw new UnauthorizedAccessException("Invalid email or password");
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            _logger.LogWarning("Login attempt failed for email {Email}: Invalid password", request.Email);
            throw new UnauthorizedAccessException("Invalid email or password");
        }

        user.LastLoginAt = DateTime.UtcNow;
        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            _logger.LogError("Failed to update user {Email} with last login time", request.Email);
            throw new InvalidOperationException("Failed to process login");
        }

        _logger.LogInformation("User {Email} logged in successfully", request.Email);
        return new AuthResponse(true);
    }
}