using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Users.Commands
{
    public record UpdateUserProfileCommand(
    Guid UserId,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    DateTime? DateOfBirth,
    string? ProfilePictureUrl,
    string? ProfilePictureObjectKey,
    string? Bio,
    string? CompanyName,
    string? MusicalGenres,
    string? Instruments,
    string? Website) : IRequest<Result>;
}