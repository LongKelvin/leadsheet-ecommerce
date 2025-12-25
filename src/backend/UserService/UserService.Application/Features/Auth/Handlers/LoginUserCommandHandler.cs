using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Constants;
using UserService.Application.Common.Models;
using UserService.Application.Features.Auth.Commands;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.DTOs.Mappers;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Auth.Handlers;

public class LoginUserCommandHandler(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    ILogger<LoginUserCommandHandler> logger,
    IDateTimeProvider dateTimeProvider,
    IRoleRepository roleRepository) : IRequestHandler<LoginUserCommand, Result<UserDto>>
{
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly ILogger<LoginUserCommandHandler> _logger = logger;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;
    private readonly IRoleRepository _roleRepository = roleRepository;

    public async Task<Result<UserDto>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.EmailOrUserName) ?? await _userManager.FindByNameAsync(request.EmailOrUserName);
        if (user == null)
        {
            _logger.LogWarning("Login attempt failed for non-existent email: {Email}", request.EmailOrUserName);
            return Result<UserDto>.Failure("Invalid credentials.", $"{UserConstantMessage.UserNotFound}");
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login attempt for inactive user: {Email}", request.EmailOrUserName);
            return Result<UserDto>.Failure("Account is inactive.", $"{UserConstantMessage.UserIsInactive}");
        }

        if (user.LockoutEnd != null && user.LockoutEnd > _dateTimeProvider.OffsetUtcNow)
        {
            _logger.LogWarning("Login attempt for locked out user: {Email}", request.EmailOrUserName);
            return Result<UserDto>.Failure("Account is locked out.", $"{UserConstantMessage.UserIsInactive}");
        }

        // For OpenIddict password grant, SignInManager.PasswordSignInAsync is often used directly in ConnectController.
        // This command handler would primarily validate.
        var canSignIn = await _signInManager.CanSignInAsync(user);
        if (!canSignIn)
        {
            if (!await _userManager.IsEmailConfirmedAsync(user))
            {
                _logger.LogWarning("Login attempt for user with unconfirmed email: {Email}", request.EmailOrUserName);
                return Result<UserDto>.Failure("Email not confirmed.", "EMAIL_NOT_CONFIRMED");
            }
            // Other reasons CanSignIn might be false
            _logger.LogWarning("Login attempt failed for user {Email} due to CanSignIn checks.", request.EmailOrUserName);
            return Result<UserDto>.Failure("Login not allowed at this time.", "LOGIN_NOT_ALLOWED");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            // Handle lockout increment from UserManager
            await _userManager.AccessFailedAsync(user);
            _logger.LogWarning("Login attempt with invalid password for email: {Email}", request.EmailOrUserName);
            return Result<UserDto>.Failure("Invalid credentials.", "INVALID_CREDENTIALS");
        }

        // Reset access failed count on successful password check (before token issuance)
        await _userManager.ResetAccessFailedCountAsync(user);

        user.LastLoginAt = _dateTimeProvider.UtcNow;
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("Credentials validated successfully for user: {Email}", request.EmailOrUserName);
        // For an API using OpenIddict, the actual token is obtained from /connect/token.
        // This command confirms credentials are valid for that step.

        var rolesByUser = await _roleRepository.GetUserRolesAsync(user.Id);
        if (!rolesByUser.Any())
            return Result<UserDto>.Success(UserMapper.ToUserDto(user)!);

        var roleName = rolesByUser.Select(x => x.Name).ToList();
        var userDto = UserMapper.ToUserDto(user, roleName!);

        return Result<UserDto>.Success(userDto!);
    }
}