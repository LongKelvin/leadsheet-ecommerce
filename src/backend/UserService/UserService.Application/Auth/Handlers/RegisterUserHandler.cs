// Ignore Spelling: Frontend

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UserService.Application.Auth.Commands;
using UserService.Application.Interfaces;
using UserService.Contracts.Auth;
using UserService.Contracts.Auth.Email;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers;

public class RegisterUserHandler(
    UserManager<ApplicationUser> userManager,
    IEmailService emailService,
    IOptions<EmailFrontendOptions> frontendOptions,
    ILogger<RegisterUserHandler> logger) : IRequestHandler<RegisterUserCommand, AuthResponse>
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly ILogger<RegisterUserHandler> _logger = logger;
    private readonly IEmailService _emailService = emailService;
    private readonly string _verificationUrl = frontendOptions.Value.VerificationUrl;

    public async Task<AuthResponse> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = request.UserName,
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

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var verificationLink = $"{_verificationUrl}?userId={user.Id}&token={Uri.EscapeDataString(token)}";

        try
        {
            await _emailService.SendVerificationEmailAsync(user.Email, user.DisplayName, verificationLink);
            _logger.LogInformation("Verification email sent for UserId {UserId}", user.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to send verification email for UserId {UserId}: {Error}", user.Id, ex.Message);
            // Proceed with registration, allow retry via resend endpoint later
        }

        _logger.LogInformation("Successfully registered user {Email}", request.Email);
        return new AuthResponse(true, ["Please verify your email to complete registration."]);
    }
}