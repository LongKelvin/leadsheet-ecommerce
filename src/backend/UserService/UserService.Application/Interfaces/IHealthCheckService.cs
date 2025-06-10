using UserService.Contracts.Health;

namespace UserService.Application.Interfaces
{
    public interface IHealthCheckService
    {
        Task<HealthStatus> GetHealthStatusAsync();
    }
}
