using Microsoft.EntityFrameworkCore;

using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class AuditLogRepository(UserDbContext context) : BaseRepository<AuditLogEntry>(context), IAuditLogRepository
    {

        // Override Remove and Update to prevent modification of audit logs through base methods if desired
        public override void Remove(AuditLogEntry entity)
        {
            throw new InvalidOperationException("Audit log entries cannot be removed directly.");
        }
        public override void Update(AuditLogEntry entity)
        {
            throw new InvalidOperationException("Audit log entries cannot be updated directly.");
        }


        public async Task<IEnumerable<AuditLogEntry>> GetByUserIdAsync(Guid userId, int pageNumber, int pageSize)
        {
            return await _dbSet
                .Where(log => log.UserId == userId)
                .OrderByDescending(log => log.Timestamp)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<AuditLogEntry>> GetByEntityTypeAndIdAsync(string entityType, string entityId, int pageNumber, int pageSize)
        {
            return await _dbSet
                .Where(log => log.EntityType == entityType && log.EntityId == entityId)
                .OrderByDescending(log => log.Timestamp)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<AuditLogEntry>> GetByActionTypeAsync(string actionType, int pageNumber, int pageSize)
        {
            return await _dbSet
                .Where(log => log.ActionType == actionType)
                .OrderByDescending(log => log.Timestamp)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<(IEnumerable<AuditLogEntry> Logs, int TotalCount)> GetPaginatedAuditLogsAsync(
            int pageNumber,
            int pageSize,
            Guid? userId = null,
            string? actionType = null,
            string? entityType = null,
            string? entityId = null,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var query = _dbSet.AsQueryable();

            if (userId.HasValue)
            {
                query = query.Where(log => log.UserId == userId.Value);
            }
            if (!string.IsNullOrWhiteSpace(actionType))
            {
                query = query.Where(log => log.ActionType.Contains(actionType, StringComparison.CurrentCultureIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(entityType))
            {
                query = query.Where(log => log.EntityType != null && log.EntityType.Contains(entityType, StringComparison.CurrentCultureIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(entityId))
            {
                query = query.Where(log => log.EntityId != null && log.EntityId == entityId);
            }
            if (startDate.HasValue)
            {
                query = query.Where(log => log.Timestamp >= startDate.Value);
            }
            if (endDate.HasValue)
            {
                query = query.Where(log => log.Timestamp <= endDate.Value);
            }

            var totalCount = await query.CountAsync();
            var logs = await query
                .OrderByDescending(log => log.Timestamp)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (logs, totalCount);
        }
    }
}
