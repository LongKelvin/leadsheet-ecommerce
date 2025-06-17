using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Auth.Commands;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers;

public class RegisterUserHandler(
    UserManager<ApplicationUser> userManager,
    ILogger<RegisterUserHandler> logger) : IRequestHandler<RegisterUserCommand, AuthResponse>
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly ILogger<RegisterUserHandler> _logger = logger;

    public async Task<AuthResponse> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName,
            FirstName = request.FirstName,
            LastName = request.LastName,
            IsEmailVerified = false,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password) ?? throw new InvalidOperationException($"Registration failed, result is null");

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            _logger.LogWarning("User registration failed for email {Email}: {Errors}", request!.Email, errors);
            throw new InvalidOperationException($"Registration failed: {errors}");
        }

        _logger.LogInformation("User {Email} registered successfully", request.Email);
        return new AuthResponse(true);
    }
}