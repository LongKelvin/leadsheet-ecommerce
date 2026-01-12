using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Data.Configurations;

/// <summary>
/// Entity Framework configuration for BulkPricingTier entity
/// </summary>
public class BulkPricingTierConfiguration : IEntityTypeConfiguration<BulkPricingTier>
{
    public void Configure(EntityTypeBuilder<BulkPricingTier> builder)
    {
        builder.ToTable("bulk_pricing_tiers", t =>
        {
            t.HasCheckConstraint("CK_bulk_pricing_tiers_min_quantity_positive", 
                "min_quantity > 0");

            t.HasCheckConstraint("CK_bulk_pricing_tiers_max_quantity_greater_than_min", 
                "max_quantity IS NULL OR max_quantity >= min_quantity");

            t.HasCheckConstraint("CK_bulk_pricing_tiers_discount_valid", 
                "(discount_percentage IS NOT NULL AND discount_percentage > 0 AND discount_percentage <= 100) OR " +
                "(fixed_discount_amount IS NOT NULL AND fixed_discount_amount > 0)");

            t.HasCheckConstraint("CK_bulk_pricing_tiers_single_discount_type", 
                "(discount_percentage IS NOT NULL AND fixed_discount_amount IS NULL) OR " +
                "(discount_percentage IS NULL AND fixed_discount_amount IS NOT NULL)");
        });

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

        // Tier information
        builder.Property(x => x.TierName)
            .HasColumnName("tier_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(500);

        // Quantity range
        builder.Property(x => x.MinQuantity)
            .HasColumnName("min_quantity")
            .IsRequired();

        builder.Property(x => x.MaxQuantity)
            .HasColumnName("max_quantity");

        // Discount details
        builder.Property(x => x.DiscountPercentage)
            .HasColumnName("discount_percentage")
            .HasPrecision(5, 2);

        builder.Property(x => x.FixedDiscountAmount)
            .HasColumnName("fixed_discount_amount")
            .HasPrecision(18, 2);

        // Priority and status
        builder.Property(x => x.Priority)
            .HasColumnName("priority")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        // Audit fields
        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.LeadSheetId)
            .HasDatabaseName("idx_bulk_pricing_tiers_leadsheet_id");

        builder.HasIndex(x => x.CurrencyId)
            .HasDatabaseName("idx_bulk_pricing_tiers_currency_id");

        builder.HasIndex(x => new { x.LeadSheetId, x.CurrencyId })
            .HasDatabaseName("idx_bulk_pricing_tiers_leadsheet_currency");

        builder.HasIndex(x => x.TierName)
            .HasDatabaseName("idx_bulk_pricing_tiers_tier_name");

        builder.HasIndex(x => x.MinQuantity)
            .HasDatabaseName("idx_bulk_pricing_tiers_min_quantity");

        builder.HasIndex(x => x.MaxQuantity)
            .HasDatabaseName("idx_bulk_pricing_tiers_max_quantity");

        builder.HasIndex(x => new { x.MinQuantity, x.MaxQuantity })
            .HasDatabaseName("idx_bulk_pricing_tiers_quantity_range");

        builder.HasIndex(x => x.Priority)
            .HasDatabaseName("idx_bulk_pricing_tiers_priority");

        builder.HasIndex(x => x.IsActive)
            .HasDatabaseName("idx_bulk_pricing_tiers_is_active");

        builder.HasIndex(x => x.CreatedBy)
            .HasDatabaseName("idx_bulk_pricing_tiers_created_by");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("idx_bulk_pricing_tiers_created_at");

        // Composite index for efficient tier lookup
        builder.HasIndex(x => new { x.LeadSheetId, x.CurrencyId, x.MinQuantity, x.IsActive })
            .HasDatabaseName("idx_bulk_pricing_tiers_lookup");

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