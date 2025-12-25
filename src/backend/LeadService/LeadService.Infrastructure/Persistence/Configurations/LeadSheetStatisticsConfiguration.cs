using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetStatisticsConfiguration : IEntityTypeConfiguration<LeadSheetStatistics>
{
    public void Configure(EntityTypeBuilder<LeadSheetStatistics> builder)
    {
        // Table mapping
        builder.ToTable("leadsheet_statistics", "leadservice");

        // Primary key
        builder.HasKey(lss => lss.Id)
            .HasName("pk_leadsheet_statistics");

        builder.Property(lss => lss.Id)
            .IsRequired()
            .HasColumnName("id");

        // Properties
        builder.Property(lss => lss.LeadSheetId)
            .IsRequired()
            .HasColumnName("leadsheet_id");

        builder.Property(lss => lss.ViewCount)
            .IsRequired()
            .HasDefaultValue(0)
            .HasColumnName("view_count");

        builder.Property(lss => lss.DownloadCount)
            .IsRequired()
            .HasDefaultValue(0)
            .HasColumnName("download_count");

        builder.Property(lss => lss.FavoriteCount)
            .IsRequired()
            .HasDefaultValue(0)
            .HasColumnName("favorite_count");

        builder.Property(lss => lss.PurchaseCount)
            .IsRequired()
            .HasDefaultValue(0)
            .HasColumnName("purchase_count");

        builder.Property(lss => lss.RatingCount)
            .IsRequired()
            .HasDefaultValue(0)
            .HasColumnName("rating_count");

        builder.Property(lss => lss.AverageRating)
            .HasColumnType("decimal(3,2)")
            .HasColumnName("average_rating");

        builder.Property(lss => lss.LastViewedAt)
            .HasColumnName("last_viewed_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lss => lss.LastDownloadedAt)
            .HasColumnName("last_downloaded_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lss => lss.LastPurchasedAt)
            .HasColumnName("last_purchased_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lss => lss.LastRatedAt)
            .HasColumnName("last_rated_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lss => lss.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lss => lss.UpdatedAt)
            .IsRequired()
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        // Domain Events
        builder.Ignore(lss => lss.DomainEvents);

        // Relationships
        builder.HasOne(lss => lss.LeadSheet)
            .WithOne(ls => ls.Statistics)
            .HasForeignKey<LeadSheetStatistics>(lss => lss.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_leadsheet_statistics_leadsheet");

        // Indexes for performance and analytics
        builder.HasIndex(lss => lss.ViewCount)
            .HasDatabaseName("idx_leadsheet_statistics_view_count");

        builder.HasIndex(lss => lss.DownloadCount)
            .HasDatabaseName("idx_leadsheet_statistics_download_count");

        builder.HasIndex(lss => lss.FavoriteCount)
            .HasDatabaseName("idx_leadsheet_statistics_favorite_count");

        builder.HasIndex(lss => lss.AverageRating)
            .HasDatabaseName("idx_leadsheet_statistics_average_rating");

        builder.HasIndex(lss => lss.PurchaseCount)
            .HasDatabaseName("idx_leadsheet_statistics_purchase_count");

        builder.HasIndex(lss => lss.LastViewedAt)
            .HasDatabaseName("idx_leadsheet_statistics_last_viewed_at");

        builder.HasIndex(lss => lss.UpdatedAt)
            .HasDatabaseName("idx_leadsheet_statistics_updated_at");

        // Composite indexes for complex queries
        builder.HasIndex(lss => new { lss.AverageRating, lss.RatingCount })
            .HasDatabaseName("idx_leadsheet_statistics_rating_composite");

        builder.HasIndex(lss => new { lss.ViewCount, lss.DownloadCount })
            .HasDatabaseName("idx_leadsheet_statistics_activity_composite");

        // Unique constraint - one statistics record per leadsheet
        builder.HasIndex(lss => lss.LeadSheetId)
            .IsUnique()
            .HasDatabaseName("uq_leadsheet_statistics_leadsheet_id");
    }
}
