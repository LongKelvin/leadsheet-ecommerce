using LeadService.Domain.Entities;
using LeadService.Domain.Enums;

namespace LeadService.Domain.Interfaces;

public interface ILeadSheetRepository
{
    Task<LeadSheet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<LeadSheet>> GetByCreatedByAsync(Guid createdBy, CancellationToken cancellationToken = default);
    Task<IEnumerable<LeadSheet>> GetPublishedAsync(int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<IEnumerable<LeadSheet>> SearchAsync(string searchTerm, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<LeadSheet> AddAsync(LeadSheet leadSheet, CancellationToken cancellationToken = default);
    Task<LeadSheet> UpdateAsync(LeadSheet leadSheet, CancellationToken cancellationToken = default);
    Task<LeadSheetFile> AddFileAsync(Guid leadSheetId, FileType fileType, Guid fileId, string objectKey, 
        string? originalFileName, long? fileSizeBytes, string? mimeType, CancellationToken cancellationToken = default);
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    Task<int> CountPublishedAsync(CancellationToken cancellationToken = default);
    
    // Enhanced pagination methods
    Task<IEnumerable<LeadSheet>> GetAllPaginatedAsync(int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<IEnumerable<LeadSheet>> GetByCreatedByPaginatedAsync(Guid createdBy, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<IEnumerable<LeadSheet>> GetByStatusAsync(LeadSheetStatus status, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<int> CountByCreatedByAsync(Guid createdBy, CancellationToken cancellationToken = default);
    Task<int> CountByStatusAsync(LeadSheetStatus status, CancellationToken cancellationToken = default);
}