using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.DTOs.Mappers;
using UserService.Application.Features.Users.Queries;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.Handlers
{
    public class GetCurrentUserProfileQueryHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<GetCurrentUserProfileQueryHandler> logger) : IRequestHandler<GetCurrentUserProfileQuery, Result<UserProfileDto>>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;

        private readonly ILogger<GetCurrentUserProfileQueryHandler> _logger = logger;

        public async Task<Result<UserProfileDto>> Handle(GetCurrentUserProfileQuery request, CancellationToken cancellationToken)
        {
            // UserManager.Users gives IQueryable, allowing Includes
            var user = await _userManager.Users
                .Include(u => u.Preferences)
                .Include(u => u.Addresses)
                .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

            if (user == null)
            {
                _logger.LogWarning("User profile not found for ID: {UserId}", request.UserId);
                return Result<UserProfileDto>.Failure("User profile not found.", "USER_PROFILE_NOT_FOUND");
            }

            var userProfileDto = UserMapper.ToUserProfileDto(user);

            var roles = await _userManager.GetRolesAsync(user);
            userProfileDto!.Roles = [.. roles];

            return Result<UserProfileDto>.Success(userProfileDto);
        }
    }
}