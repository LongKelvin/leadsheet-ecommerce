using UserService.Application.Common.Models.Health;

namespace UserService.Application.Interfaces
{
    public interface IHealthCheckService
    {
        Task<HealthStatus> GetHealthStatusAsync();
    }
}
