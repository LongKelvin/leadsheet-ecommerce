using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;

#nullable disable

namespace UserService.Application.Features.Users.DTOs.Mappers
{
    /// <summary>
    /// Provides static methods for mapping from RegisterUserCommand to ApplicationUser entity.
    /// </summary>
    public static class RegisterCommandMapper
    {
        /// <summary>
        /// Maps a RegisterUserCommand to a new ApplicationUser entity.
        /// </summary>
        /// <param name="command">The RegisterUserCommand to map from.</param>
        /// <returns>A new ApplicationUser entity instance.</returns>
        public static ApplicationUser ToApplicationUser(this RegisterUserCommand command)
        {
            if (command == null)
                return null;

            return new ApplicationUser
            {
                Id = Guid.NewGuid(), // Generate new ID for a new user
                FirstName = command.FirstName,
                LastName = command.LastName,
                Email = command.Email,
                UserName = command.UserName,
                NormalizedUserName = command.Email.ToUpperInvariant(), // Important for Identity lookups
                NormalizedEmail = command.Email.ToUpperInvariant(),   // Important for Identity lookups
                SecurityStamp = Guid.NewGuid().ToString(), // Essential for Identity security
            };
        }
    }
}
