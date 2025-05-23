// Ignore Spelling: Dtos Dto

namespace UserService.Application.Dtos
{
    public record HealthStatusDto(
    string Status,
    string Environment,
    string Database,
    string Timestamp,
    string Version
);
}
