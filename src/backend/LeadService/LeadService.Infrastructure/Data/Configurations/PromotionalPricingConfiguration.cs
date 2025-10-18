using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Data.Configurations;

/// <summary>
/// Entity Framework configuration for PromotionalPricing entity
/// </summary>
public class PromotionalPricingConfiguration : IEntityTypeConfiguration<PromotionalPricing>
{
    public void Configure(EntityTypeBuilder<PromotionalPricing> builder)
    {
        builder.ToTable("promotional_pricing");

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

        // Campaign information
        builder.Property(x => x.CampaignName)
            .HasColumnName("campaign_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000);

        // Discount details
        builder.Property(x => x.DiscountPercentage)
            .HasColumnName("discount_percentage")
            .HasPrecision(5, 2)
            .IsRequired();

        // Validity period
        builder.Property(x => x.StartDate)
            .HasColumnName("start_date")
            .IsRequired();

        builder.Property(x => x.EndDate)
            .HasColumnName("end_date")
            .IsRequired();

        // Usage limits
        builder.Property(x => x.MaxUses)
            .HasColumnName("max_uses");

        builder.Property(x => x.CurrentUses)
            .HasColumnName("current_uses")
            .HasDefaultValue(0)
            .IsRequired();

        // Targeting
        builder.Property(x => x.TargetAudience)
            .HasColumnName("target_audience")
            .HasMaxLength(100);

        // Status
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
            .HasDatabaseName("idx_promotional_pricing_leadsheet_id");

        builder.HasIndex(x => x.CurrencyId)
            .HasDatabaseName("idx_promotional_pricing_currency_id");

        builder.HasIndex(x => new { x.LeadSheetId, x.CurrencyId })
            .HasDatabaseName("idx_promotional_pricing_leadsheet_currency");

        builder.HasIndex(x => x.CampaignName)
            .HasDatabaseName("idx_promotional_pricing_campaign_name");

        builder.HasIndex(x => x.StartDate)
            .HasDatabaseName("idx_promotional_pricing_start_date");

        builder.HasIndex(x => x.EndDate)
            .HasDatabaseName("idx_promotional_pricing_end_date");

        builder.HasIndex(x => new { x.StartDate, x.EndDate })
            .HasDatabaseName("idx_promotional_pricing_validity_period");

        builder.HasIndex(x => x.IsActive)
            .HasDatabaseName("idx_promotional_pricing_is_active");

        builder.HasIndex(x => x.TargetAudience)
            .HasDatabaseName("idx_promotional_pricing_target_audience");

        builder.HasIndex(x => x.CreatedBy)
            .HasDatabaseName("idx_promotional_pricing_created_by");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("idx_promotional_pricing_created_at");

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