using UserService.Domain.Entities;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IAuditLogRepository : IBaseRepository<AuditLogEntry>
    {
        Task<IEnumerable<AuditLogEntry>> GetByUserIdAsync(Guid userId, int pageNumber, int pageSize);

        Task<IEnumerable<AuditLogEntry>> GetByEntityTypeAndIdAsync(string entityType, string entityId, int pageNumber, int pageSize);

        Task<IEnumerable<AuditLogEntry>> GetByActionTypeAsync(string actionType, int pageNumber, int pageSize);

        Task<(IEnumerable<AuditLogEntry> Logs, int TotalCount)> GetPaginatedAuditLogsAsync(
            int pageNumber,
            int pageSize,
            Guid? userId = null,
            string? actionType = null,
            string? entityType = null,
            string? entityId = null,
            DateTime? startDate = null,
            DateTime? endDate = null);
    }
}