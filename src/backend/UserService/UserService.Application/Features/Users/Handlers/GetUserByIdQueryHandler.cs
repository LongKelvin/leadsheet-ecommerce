using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.DTOs.Mappers;
using UserService.Application.Features.Users.Queries;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Users.Handlers
{
    public class GetUserByIdQueryHandler(
        IUserRepository userRepository,
        UserManager<ApplicationUser> userManager,
        ILogger<GetUserByIdQueryHandler> logger) : IRequestHandler<GetUserByIdQuery, Result<UserDto>>
    {
        private readonly IUserRepository _userRepository = userRepository;
        private readonly UserManager<ApplicationUser> _userManager = userManager; // For roles
        private readonly ILogger<GetUserByIdQueryHandler> _logger = logger;

        public async Task<Result<UserDto>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetUserByIdAsync(request.UserId,
        u => u.Profile!,
    u => u.UserRoles,
    u => u.Preferences,
    u => u.Addresses);

            if (user == null)
            {
                _logger.LogWarning("User not found with ID: {UserId}", request.UserId);
                return Result<UserDto>.Failure("User not found.", "USER_NOT_FOUND");
            }

            var roles = await _userManager.GetRolesAsync(user);
            var userDto = UserMapper.ToUserDto(user, [.. roles]);

            return Result<UserDto>.Success(userDto!);
        }
    }
}