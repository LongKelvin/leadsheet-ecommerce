using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Auth.Queries;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers
{
    public class GetUserByIdHandler(UserManager<ApplicationUser> userManager, ILogger<GetUserByIdHandler> logger)
        : IRequestHandler<GetUserByIdQuery, UserProfileResponse>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly ILogger<GetUserByIdHandler> _logger = logger;

        public async Task<UserProfileResponse> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.UserId))
            {
                _logger.LogWarning("Get user profile failed: UserId is null or empty");
                throw new ArgumentException("UserId cannot be null or empty");
            }

            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
            {
                _logger.LogWarning("Get user profile failed for UserId {UserId}: User not found", request.UserId);
                throw new KeyNotFoundException("User not found");
            }

            _logger.LogInformation("Successfully retrieved profile for UserId {UserId}", request.UserId);
            return new UserProfileResponse(user.Id.ToString(), user.Email!, user.UserName!, user.DisplayName!, user.FirstName!, user.LastName!, user.LastLoginAt);
        }
    }
}