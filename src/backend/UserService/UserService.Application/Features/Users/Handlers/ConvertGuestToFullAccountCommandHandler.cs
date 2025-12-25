using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using UserService.Application.Features.Users.Commands;
using UserService.Application.Features.Users.DTOs;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.Handlers;

/// <summary>
/// Handler for converting guest user accounts to full accounts with password.
/// </summary>
public sealed class ConvertGuestToFullAccountCommandHandler 
    : IRequestHandler<ConvertGuestToFullAccountCommand, ConvertGuestToFullAccountResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<ConvertGuestToFullAccountCommandHandler> _logger;

    public ConvertGuestToFullAccountCommandHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<ConvertGuestToFullAccountCommandHandler> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<ConvertGuestToFullAccountResponse> Handle(
        ConvertGuestToFullAccountCommand request, 
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Converting guest user {UserId} to full account", request.UserId);

        // Find user
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null)
        {
            _logger.LogWarning("User {UserId} not found", request.UserId);
            throw new InvalidOperationException($"User {request.UserId} not found");
        }

        // Verify it's a guest account
        if (!user.IsGuestAccount)
        {
            _logger.LogWarning("User {UserId} is not a guest account", request.UserId);
            throw new InvalidOperationException($"User {request.UserId} is not a guest account");
        }

        // Add password using UserManager (includes hashing and validation)
        var passwordHasher = _userManager.PasswordHasher;
        var hashedPassword = passwordHasher.HashPassword(user, request.Password);

        // Convert to full account
        user.ConvertToFullAccount(hashedPassword);

        // Update user
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            _logger.LogError("Failed to convert guest user {UserId}: {Errors}", request.UserId, errors);
            throw new InvalidOperationException($"Failed to convert guest user: {errors}");
        }

        _logger.LogInformation("Successfully converted guest user {UserId} to full account", request.UserId);

        return new ConvertGuestToFullAccountResponse
        {
            UserId = user.Id,
            Email = user.Email!,
            IsGuestAccount = user.IsGuestAccount,
            ConvertedAt = user.GuestConvertedAt ?? DateTime.UtcNow
        };
    }
}
