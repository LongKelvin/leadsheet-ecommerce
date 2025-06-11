// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;

using UserService.Application.Auth.Commands;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers
{
    public class RegisterUserHandler : IRequestHandler<RegisterUserCommand, AuthResponse>
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITokenService _tokenService;

        public RegisterUserHandler(UserManager<ApplicationUser> userManager, ITokenService tokenService)
        {
            _userManager = userManager;
            _tokenService = tokenService;
        }

        public async Task<AuthResponse> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
        {
            if (request.Password != request.ConfirmPassword)
                throw new ArgumentException("Passwords do not match.");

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

            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"ApplicationUser creation failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            // Assign Member role
            var roleResult = await _userManager.AddToRoleAsync(user, "Member");
            if (!roleResult.Succeeded)
            {
                // Cleanup: Delete user if role assignment fails
                await _userManager.DeleteAsync(user);
                throw new InvalidOperationException($"Role assignment failed: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}");
            }



            var token = await _tokenService.GenerateTokenAsync(user);

            return new AuthResponse(token.AccessToken, token.ExpiresAt);
        }
    }

}
