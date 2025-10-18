using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for LeadSheetPricing entity
/// Configures table schema, relationships, indexes, and constraints
/// </summary>
public class LeadSheetPricingConfiguration : IEntityTypeConfiguration<LeadSheetPricing>
{
    public void Configure(EntityTypeBuilder<LeadSheetPricing> builder)
    {
        // Table configuration
        builder.ToTable("leadsheet_pricing", "leadservice");

        // Primary key
        builder.HasKey(lsp => lsp.Id)
            .HasName("pk_leadsheet_pricing");

        builder.Property(lsp => lsp.Id)
            .IsRequired()
            .HasColumnName("id");

        // Foreign keys
        builder.Property(lsp => lsp.LeadSheetId)
            .IsRequired()
            .HasColumnName("leadsheet_id");

        builder.Property(lsp => lsp.CurrencyId)
            .IsRequired()
            .HasColumnName("currency_id");

        // Pricing fields
        builder.Property(lsp => lsp.BasePrice)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasColumnName("base_price");

        // Discount fields
        builder.Property(lsp => lsp.DiscountPercentage)
            .HasColumnType("decimal(5,2)")
            .HasColumnName("discount_percentage")
            .HasDefaultValue(0);

        builder.Property(lsp => lsp.DiscountAmount)
            .HasColumnType("decimal(18,2)")
            .HasColumnName("discount_amount")
            .HasDefaultValue(0);

        builder.Property(lsp => lsp.DiscountStartDate)
            .HasColumnName("discount_start_date")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsp => lsp.DiscountEndDate)
            .HasColumnName("discount_end_date")
            .HasColumnType("timestamp with time zone");

        // Effective period
        builder.Property(lsp => lsp.EffectiveFrom)
            .IsRequired()
            .HasColumnName("effective_from")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("NOW()");

        builder.Property(lsp => lsp.EffectiveUntil)
            .HasColumnName("effective_until")
            .HasColumnType("timestamp with time zone");

        // Status fields
        builder.Property(lsp => lsp.IsActive)
            .IsRequired()
            .HasDefaultValue(true)
            .HasColumnName("is_active");

        // Audit fields
        builder.Property(lsp => lsp.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("NOW()");

        builder.Property(lsp => lsp.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        // Relationships
        builder.HasOne(lsp => lsp.LeadSheet)
            .WithOne(ls => ls.Pricing)
            .HasForeignKey<LeadSheetPricing>(lsp => lsp.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_leadsheet_pricing_leadsheet");

        builder.HasOne(lsp => lsp.Currency)
            .WithMany()
            .HasForeignKey(lsp => lsp.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_leadsheet_pricing_currency");

        // Indexes for performance
        builder.HasIndex(lsp => lsp.LeadSheetId)
            .HasDatabaseName("ix_leadsheet_pricing_leadsheet_id");

        builder.HasIndex(lsp => lsp.CurrencyId)
            .HasDatabaseName("ix_leadsheet_pricing_currency_id");

        builder.HasIndex(lsp => lsp.IsActive)
            .HasDatabaseName("ix_leadsheet_pricing_is_active");

        builder.HasIndex(lsp => lsp.BasePrice)
            .HasDatabaseName("ix_leadsheet_pricing_base_price");

        // Composite index for discount period queries
        builder.HasIndex(lsp => new { lsp.DiscountStartDate, lsp.DiscountEndDate })
            .HasDatabaseName("ix_leadsheet_pricing_discount_period");

        // Composite index for effective pricing queries
        builder.HasIndex(lsp => new { lsp.EffectiveFrom, lsp.EffectiveUntil, lsp.IsActive })
            .HasDatabaseName("ix_leadsheet_pricing_effective_period");

        // Domain events
        builder.Ignore(lsp => lsp.DomainEvents);
    }
}
