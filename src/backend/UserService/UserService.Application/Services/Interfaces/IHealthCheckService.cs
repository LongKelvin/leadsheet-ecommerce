using UserService.Application.Dtos;

namespace UserService.Application.Services.Interfaces
{
    public interface IHealthCheckService
    {
        Task<HealthStatusDto> GetHealthStatusAsync();
    }
}
