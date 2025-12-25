using Microsoft.EntityFrameworkCore;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Repositories;

namespace NotificationService.Infrastructure.Persistence;

/// <summary>
/// Repository implementation for email notifications.
/// </summary>
public sealed class EmailNotificationRepository : IEmailNotificationRepository
{
    private readonly NotificationDbContext _context;

    public EmailNotificationRepository(NotificationDbContext context)
    {
        _context = context;
    }

    public async Task<EmailNotification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.EmailNotifications.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<IReadOnlyList<EmailNotification>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _context.EmailNotifications
            .Where(n => n.OrderId == orderId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(EmailNotification notification, CancellationToken cancellationToken = default)
    {
        await _context.EmailNotifications.AddAsync(notification, cancellationToken);
    }

    public Task UpdateAsync(EmailNotification notification, CancellationToken cancellationToken = default)
    {
        _context.EmailNotifications.Update(notification);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
