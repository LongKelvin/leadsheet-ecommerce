using FileDeliveryService.Domain.Entities;
using FileDeliveryService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FileDeliveryService.Infrastructure.Persistence;

/// <summary>
/// Database context for file delivery records.
/// </summary>
public sealed class FileDeliveryDbContext : DbContext
{
    public FileDeliveryDbContext(DbContextOptions<FileDeliveryDbContext> options)
        : base(options)
    {
    }

    public DbSet<FileDelivery> FileDeliveries => Set<FileDelivery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<FileDelivery>(entity =>
        {
            entity.ToTable("file_deliveries");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.OrderId).HasColumnName("order_id").IsRequired();
            entity.Property(e => e.LeadSheetId).HasColumnName("lead_sheet_id").IsRequired();
            entity.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(e => e.BuyerEmail).HasColumnName("buyer_email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Token).HasColumnName("token").HasMaxLength(100).IsRequired();
            entity.Property(e => e.ExpiresAt).HasColumnName("expires_at").IsRequired();
            entity.Property(e => e.Status).HasColumnName("status")
                .HasConversion(
                    v => v.ToString(),
                    v => Enum.Parse<DeliveryStatus>(v))
                .HasMaxLength(50);
            entity.Property(e => e.DownloadedAt).HasColumnName("downloaded_at");
            entity.Property(e => e.DownloadCount).HasColumnName("download_count").HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.RevokedAt).HasColumnName("revoked_at");
            entity.Property(e => e.RevokedReason).HasColumnName("revoked_reason").HasMaxLength(500);
            entity.Property(e => e.LeadSheetTitle).HasColumnName("lead_sheet_title").HasMaxLength(500);
            entity.Property(e => e.StorageObjectKey).HasColumnName("storage_object_key").HasMaxLength(1000);

            // Indexes
            entity.HasIndex(e => e.OrderId).HasDatabaseName("ix_file_deliveries_order_id");
            entity.HasIndex(e => e.Token).IsUnique().HasDatabaseName("ix_file_deliveries_token");
            entity.HasIndex(e => e.UserId).HasDatabaseName("ix_file_deliveries_user_id");
            entity.HasIndex(e => new { e.OrderId, e.Token }).HasDatabaseName("ix_file_deliveries_order_token");
        });
    }
}
