using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.DTOs.Mappers;
using UserService.Application.Features.Users.Queries;
using UserService.Application.Services;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Users.Handlers
{
    public class GetCurrentUserProfileQueryHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<GetCurrentUserProfileQueryHandler> logger,
        IUserRepository userRepository,
        IFileUrlResolver fileUrlResolver) : IRequestHandler<GetCurrentUserProfileQuery, Result<UserProfileDto>>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;

        private readonly ILogger<GetCurrentUserProfileQueryHandler> _logger = logger;
        private readonly IUserRepository _userRepository = userRepository;
        private readonly IFileUrlResolver _fileUrlResolver = fileUrlResolver;

        public async Task<Result<UserProfileDto>> Handle(GetCurrentUserProfileQuery request, CancellationToken cancellationToken)
        {
            ApplicationUser? user = await _userRepository.GetUserByIdAsync(
                request.UserId,
                x => x.Profile!,
                x => x.Addresses,
                x => x.Preferences);

            if (user == null)
            {
                _logger.LogWarning("User profile not found for ID: {UserId}", request.UserId);
                return Result<UserProfileDto>.Failure("User profile not found.", "USER_PROFILE_NOT_FOUND");
            }

            var userProfileDto = await UserMapper.ToUserProfileDtoAsync(user, _fileUrlResolver);

            var roles = await _userManager.GetRolesAsync(user);
            userProfileDto!.Roles = [.. roles];

            return Result<UserProfileDto>.Success(userProfileDto);
        }
    }
}