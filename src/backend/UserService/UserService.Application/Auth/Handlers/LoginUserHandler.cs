// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Auth.Commands;
using UserService.Application.Interfaces;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers
{
    public class LoginUserHandler(
        SignInManager<User> signInManager,
        UserManager<User> userManager,
        ILogger<LoginUserHandler> logger,
        ITokenService tokenService) : IRequestHandler<LoginUserCommand, AuthResponse>
    {
        private readonly SignInManager<User> _signInManager = signInManager;
        private readonly UserManager<User> _userManager = userManager;
        private readonly ITokenService _tokenService = tokenService;
        private readonly ILogger<LoginUserHandler> _logger = logger;

        public async Task<AuthResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                _logger.LogWarning("User is null. No user with email: {Email} found", request.Email);
                throw new ArgumentException("Invalid credentials");
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Failed to login due to UserName/Password invalid");
                throw new InvalidOperationException($"Invalid credentials for user: {request.Email}");
            }

            var token = await _tokenService.GenerateTokenAsync(user);

            return new AuthResponse(token.AccessToken, token.ExpiresAt);
        }
    }
}