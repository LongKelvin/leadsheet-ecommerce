using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Data.Configurations;

/// <summary>
/// Entity Framework configuration for PriceHistory entity
/// </summary>
public class PriceHistoryConfiguration : IEntityTypeConfiguration<PriceHistory>
{
    public void Configure(EntityTypeBuilder<PriceHistory> builder)
    {
        builder.ToTable("price_history");

        // Primary key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Foreign keys
        builder.Property(x => x.LeadSheetId)
            .HasColumnName("leadsheet_id")
            .IsRequired();

        builder.Property(x => x.CurrencyId)
            .HasColumnName("currency_id")
            .IsRequired();

        // Price fields
        builder.Property(x => x.OldPrice)
            .HasColumnName("old_price")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.NewPrice)
            .HasColumnName("new_price")
            .HasPrecision(18, 2)
            .IsRequired();

        // Change information
        builder.Property(x => x.ChangeType)
            .HasColumnName("change_type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ChangeReason)
            .HasColumnName("change_reason")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.ChangedBy)
            .HasColumnName("changed_by")
            .IsRequired();

        // Effective period
        builder.Property(x => x.EffectiveFrom)
            .HasColumnName("effective_from");

        builder.Property(x => x.EffectiveUntil)
            .HasColumnName("effective_until");

        // Metadata
        builder.Property(x => x.Metadata)
            .HasColumnName("metadata")
            .HasMaxLength(1000);

        // Audit fields
        builder.Property(x => x.ChangedAt)
            .HasColumnName("changed_at")
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.LeadSheetId)
            .HasDatabaseName("idx_price_history_leadsheet_id");

        builder.HasIndex(x => x.CurrencyId)
            .HasDatabaseName("idx_price_history_currency_id");

        builder.HasIndex(x => new { x.LeadSheetId, x.CurrencyId })
            .HasDatabaseName("idx_price_history_leadsheet_currency");

        builder.HasIndex(x => x.ChangeType)
            .HasDatabaseName("idx_price_history_change_type");

        builder.HasIndex(x => x.ChangedBy)
            .HasDatabaseName("idx_price_history_changed_by");

        builder.HasIndex(x => x.EffectiveFrom)
            .HasDatabaseName("idx_price_history_effective_from");

        builder.HasIndex(x => x.ChangedAt)
            .HasDatabaseName("idx_price_history_changed_at");

        // Relationships
        builder.HasOne<LeadSheet>()
            .WithMany()
            .HasForeignKey(x => x.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Currency>()
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}