// Ignore Spelling: Dtos Dto

namespace UserService.Contracts.Health
{
    public record HealthStatus(
    string Status,
    string Environment,
    string Database,
    string Timestamp,
    string Version
);
}
