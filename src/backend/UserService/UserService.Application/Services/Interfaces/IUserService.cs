using UserService.Application.Dtos;

namespace UserService.Application.Services.Interfaces
{
    public interface IUserService
    {
        public Task<UserResponse> RegisterAsync(RegisterRequest request);
    }
}
