using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Enums;
using OrderService.Infrastructure.Data;
using InfraOrderReadModel = OrderService.Infrastructure.ReadModels.OrderReadModel;
using AppOrderReadModel = OrderService.Application.Models.OrderReadModel;

namespace OrderService.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for OrderReadModel queries.
/// Implements Application layer interface and converts between Infrastructure entities and Application DTOs.
/// </summary>
public sealed class OrderReadModelRepository : Application.Repositories.IOrderReadModelRepository
{
    private readonly OrderDbContext _context;
    private readonly ILogger<OrderReadModelRepository> _logger;

    public OrderReadModelRepository(OrderDbContext context, ILogger<OrderReadModelRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<AppOrderReadModel?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var entity = await _context.OrderReadModels
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        return entity == null ? null : MapToDto(entity);
    }

    public async Task<(IReadOnlyList<AppOrderReadModel> Orders, int TotalCount)> GetByUserIdAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.OrderReadModels
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var dtos = entities.Select(MapToDto).ToList();
        return (dtos, totalCount);
    }

    public async Task<(IReadOnlyList<AppOrderReadModel> Orders, int TotalCount)> GetByStatusAsync(
        string status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Parse string status to enum
        if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var orderStatus))
        {
            return (new List<AppOrderReadModel>(), 0);
        }

        var query = _context.OrderReadModels
            .Where(o => o.Status == orderStatus)
            .OrderByDescending(o => o.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var dtos = entities.Select(MapToDto).ToList();
        return (dtos, totalCount);
    }

    public async Task<IReadOnlyList<AppOrderReadModel>> GetUnsentEmailOrdersAsync(
        int maxOrders = 100,
        CancellationToken cancellationToken = default)
    {
        var entities = await _context.OrderReadModels
            .Where(o => o.Status == OrderStatus.Completed && !o.EmailSent)
            .OrderBy(o => o.CompletedAt)
            .Take(maxOrders)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return entities.Select(MapToDto).ToList();
    }

    public async Task SaveAsync(AppOrderReadModel readModel, CancellationToken cancellationToken = default)
    {
        var existing = await _context.OrderReadModels
            .FirstOrDefaultAsync(o => o.Id == readModel.Id, cancellationToken);

        if (existing == null)
        {
            var entity = MapToEntity(readModel);
            await _context.OrderReadModels.AddAsync(entity, cancellationToken);
            _logger.LogDebug("Inserting new read model for order {OrderId}", readModel.Id);
        }
        else
        {
            // Update existing read model
            UpdateEntity(existing, readModel);
            _logger.LogDebug("Updating read model for order {OrderId}", readModel.Id);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkEmailSentAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _context.OrderReadModels.FindAsync(new object[] { orderId }, cancellationToken);
        if (order != null)
        {
            order.EmailSent = true;
            order.EmailSentAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Marked email as sent for order {OrderId}", orderId);
        }
    }

    public async Task IncrementEmailAttemptsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _context.OrderReadModels.FindAsync(new object[] { orderId }, cancellationToken);
        if (order != null)
        {
            order.EmailDeliveryAttempts++;
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogDebug("Incremented email attempts for order {OrderId} to {Attempts}",
                orderId, order.EmailDeliveryAttempts);
        }
    }

    /// <summary>
    /// Map Infrastructure entity to Application DTO.
    /// </summary>
    private static AppOrderReadModel MapToDto(InfraOrderReadModel entity)
    {
        return new AppOrderReadModel
        {
            Id = entity.Id,
            UserId = entity.UserId ?? Guid.Empty, // Fix: handle Guid? to Guid conversion
            LeadSheetId = entity.LeadSheetId,
            Price = entity.Price,
            Currency = entity.Currency,
            Status = entity.Status.ToString(),
            CreatedAt = entity.CreatedAt,
            CompletedAt = entity.CompletedAt,
            FailureReason = entity.FailureReason,
            UserEmail = entity.UserEmail,
            UserFullName = entity.UserFullName,
            IsAnonymousUser = entity.IsAnonymousUser,
            LeadSheetTitle = entity.LeadSheetTitle,
            LeadSheetComposer = entity.LeadSheetComposer ?? string.Empty,
            DeliveryFileId = entity.DeliveryFileId,
            DeliveryFileUrl = entity.DeliveryFileUrl,
            DeliveryFileExpiresAt = entity.DeliveryFileExpiresAt,
            EmailSent = entity.EmailSent,
            EmailSentAt = entity.EmailSentAt,
            EmailDeliveryAttempts = entity.EmailDeliveryAttempts
        };
    }

    /// <summary>
    /// Map Application DTO to Infrastructure entity (for new inserts).
    /// </summary>
    private static InfraOrderReadModel MapToEntity(AppOrderReadModel dto)
    {
        return new InfraOrderReadModel
        {
            Id = dto.Id,
            UserId = dto.UserId,
            LeadSheetId = dto.LeadSheetId,
            Price = dto.Price,
            Currency = dto.Currency,
            Status = Enum.Parse<OrderStatus>(dto.Status, ignoreCase: true),
            CreatedAt = dto.CreatedAt,
            CompletedAt = dto.CompletedAt,
            FailureReason = dto.FailureReason,
            UserEmail = dto.UserEmail,
            UserFullName = dto.UserFullName,
            IsAnonymousUser = dto.IsAnonymousUser,
            LeadSheetTitle = dto.LeadSheetTitle,
            LeadSheetComposer = dto.LeadSheetComposer,
            DeliveryFileId = dto.DeliveryFileId,
            DeliveryFileUrl = dto.DeliveryFileUrl,
            DeliveryFileExpiresAt = dto.DeliveryFileExpiresAt,
            EmailSent = dto.EmailSent,
            EmailSentAt = dto.EmailSentAt,
            EmailDeliveryAttempts = dto.EmailDeliveryAttempts
        };
    }

    /// <summary>
    /// Update existing entity from Application DTO.
    /// </summary>
    private static void UpdateEntity(InfraOrderReadModel entity, AppOrderReadModel dto)
    {
        entity.UserId = dto.UserId;
        entity.LeadSheetId = dto.LeadSheetId;
        entity.Price = dto.Price;
        entity.Currency = dto.Currency;
        entity.Status = Enum.Parse<OrderStatus>(dto.Status, ignoreCase: true);
        entity.CreatedAt = dto.CreatedAt;
        entity.CompletedAt = dto.CompletedAt;
        entity.FailureReason = dto.FailureReason;
        entity.UserEmail = dto.UserEmail;
        entity.UserFullName = dto.UserFullName;
        entity.IsAnonymousUser = dto.IsAnonymousUser;
        entity.LeadSheetTitle = dto.LeadSheetTitle;
        entity.LeadSheetComposer = dto.LeadSheetComposer;
        entity.DeliveryFileId = dto.DeliveryFileId;
        entity.DeliveryFileUrl = dto.DeliveryFileUrl;
        entity.DeliveryFileExpiresAt = dto.DeliveryFileExpiresAt;
        entity.EmailSent = dto.EmailSent;
        entity.EmailSentAt = dto.EmailSentAt;
        entity.EmailDeliveryAttempts = dto.EmailDeliveryAttempts;
    }
}
