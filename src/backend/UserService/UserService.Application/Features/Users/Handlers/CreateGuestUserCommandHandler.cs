using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using UserService.Application.Features.Users.Commands;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.Exceptions;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.Handlers;

/// <summary>
/// Handler for creating guest users for anonymous purchases.
/// Guest users can complete purchases but cannot login until converted to full account.
/// </summary>
public sealed class CreateGuestUserCommandHandler : IRequestHandler<CreateGuestUserCommand, CreateGuestUserResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CreateGuestUserCommandHandler> _logger;

    public CreateGuestUserCommandHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<CreateGuestUserCommandHandler> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<CreateGuestUserResponse> Handle(CreateGuestUserCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating guest user for email {Email}", request.Email);

        // Check if user already exists with this email
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            // If user exists and is a guest, return existing guest user
            if (existingUser.IsGuestAccount)
            {
                _logger.LogInformation("Guest user already exists for email {Email}, returning existing user {UserId}", 
                    request.Email, existingUser.Id);

                return new CreateGuestUserResponse
                {
                    GuestUserId = existingUser.Id,
                    Email = existingUser.Email!,
                    FullName = existingUser.GetFullName(),
                    IsGuestAccount = true,
                    CreatedAt = existingUser.GuestCreatedAt ?? existingUser.CreatedAt
                };
            }

            // If full account exists, throw exception (user should login)
            _logger.LogWarning("Full account already exists for email {Email}", request.Email);
            throw new UserAlreadyExistsException(
                request.Email,
                $"An account already exists with email '{request.Email}'. Please sign in instead.");
        }

        // Create new guest user
        var guestUser = ApplicationUser.CreateGuest(request.Email, request.FullName);

        var result = await _userManager.CreateAsync(guestUser);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            _logger.LogError("Failed to create guest user for email {Email}: {Errors}", request.Email, errors);
            throw new InvalidOperationException($"Failed to create guest user: {errors}");
        }

        _logger.LogInformation("Guest user created successfully: {UserId} for email {Email}", 
            guestUser.Id, guestUser.Email);

        return new CreateGuestUserResponse
        {
            GuestUserId = guestUser.Id,
            Email = guestUser.Email!,
            FullName = guestUser.GetFullName(),
            IsGuestAccount = true,
            CreatedAt = guestUser.GuestCreatedAt ?? guestUser.CreatedAt
        };
    }
}
