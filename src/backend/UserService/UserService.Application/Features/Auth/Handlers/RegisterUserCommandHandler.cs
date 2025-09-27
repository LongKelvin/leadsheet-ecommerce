// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UserService.Application.Common.Constants;
using UserService.Application.Common.Models;
using UserService.Application.Common.Models.Email;
using UserService.Application.Features.Auth.Commands;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.DTOs.Mappers;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Enums;

namespace UserService.Application.Features.Auth.Handlers
{
    public class RegisterUserCommandHandler(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IEmailService emailService,
        IOptions<EmailFrontendOptions> emailFrontendOptions,
        ILogger<RegisterUserCommandHandler> logger) : IRequestHandler<RegisterUserCommand, Result<UserDto>>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
        private readonly IEmailService _emailService = emailService;
        private readonly IOptions<EmailFrontendOptions> _emailFrontendOptions = emailFrontendOptions;
        private readonly ILogger<RegisterUserCommandHandler> _logger = logger;

        public async Task<Result<UserDto>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
        {
            var existingUserByEmail = await _userManager.FindByEmailAsync(request.Email);
            if (existingUserByEmail != null)
            {
                return Result<UserDto>.Failure($"User with email '{request.Email}' already exists.", $"{UserErrorCodes.USER_ALREADY_EXISTS}");
            }

            var existingUserByUserName = await _userManager.FindByNameAsync(request.UserName);
            if (existingUserByUserName != null)
            {
                return Result<UserDto>.Failure($"User with user name '{request.UserName}' already exists.", $"{UserErrorCodes.USER_ALREADY_EXISTS}");
            }

            var user = RegisterCommandMapper.ToApplicationUser(request);
            user.Activate();

            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning("User registration failed for {Email}: {Errors}", request.Email, errors);
                return Result<UserDto>.Failure(errors, $"{UserErrorCodes.USER_REGISTRATION_FAILED}");
            }

            // Assign default role based on UserType
            var roleName = request.UserType.ToString();
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                // Optionally create the role if it doesn't exist, or log an error
                _logger.LogWarning("Default role '{RoleName}' for UserType '{UserType}' not found during registration.", roleName, request.UserType);
            }
            else
            {
                var roleResult = await _userManager.AddToRoleAsync(user, roleName);
                if (!roleResult.Succeeded)
                {
                    _logger.LogWarning("Failed to assign role '{RoleName}' to user {UserId} during registration.", roleName, user.Id);
                }
            }


            // Send confirmation email
            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

                // Load confirmationLink (needs frontend URL from config)
                var confirmationLink = $"{_emailFrontendOptions.Value.ConfirmationUrl}/confirm-email?userId={user.Id}&token={System.Net.WebUtility.UrlEncode(token)}";

                // Send verification email
                await _emailService.SendVerificationEmailAsync(user.Email!, user.UserName!, confirmationLink);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email confirmation for user {UserId}", user.Id);
            }

            var roles = await _userManager.GetRolesAsync(user);

            var userDto = UserMapper.ToUserDto(user, [.. roles]);

            _logger.LogInformation("User {Email} registered successfully with ID {UserId}", user.Email, user.Id);
            return Result<UserDto>.Success(userDto!);
        }
    }
}