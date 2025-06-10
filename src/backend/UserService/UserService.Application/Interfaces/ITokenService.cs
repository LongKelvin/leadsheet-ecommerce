
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Interfaces
{
    public interface ITokenService
    {
        Task<AuthResponse> GenerateTokenAsync(User user);
    }
}
