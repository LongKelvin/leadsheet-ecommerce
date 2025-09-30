using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetPricingConfiguration : IEntityTypeConfiguration<LeadSheetPricing>
{
    public void Configure(EntityTypeBuilder<LeadSheetPricing> builder)
    {
        // Table mapping
        builder.ToTable("leadsheet_pricing", "leadservice");

        // Primary key
        builder.HasKey(lsp => lsp.Id)
            .HasName("pk_leadsheet_pricing");

        builder.Property(lsp => lsp.Id)
            .IsRequired()
            .HasColumnName("id");

        // Properties
        builder.Property(lsp => lsp.LeadSheetId)
            .IsRequired()
            .HasColumnName("leadsheet_id");

        builder.Property(lsp => lsp.BasePrice)
            .IsRequired()
            .HasColumnType("decimal(10,2)")
            .HasColumnName("base_price");

        builder.Property(lsp => lsp.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("USD")
            .HasColumnName("currency");

        builder.Property(lsp => lsp.IsActive)
            .IsRequired()
            .HasDefaultValue(true)
            .HasColumnName("is_active");

        builder.Property(lsp => lsp.EffectiveFrom)
            .IsRequired()
            .HasColumnName("effective_from")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsp => lsp.EffectiveUntil)
            .HasColumnName("effective_until")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsp => lsp.DiscountPercentage)
            .HasColumnType("decimal(5,2)")
            .HasColumnName("discount_percentage");

        builder.Property(lsp => lsp.DiscountAmount)
            .HasColumnType("decimal(10,2)")
            .HasColumnName("discount_amount");

        builder.Property(lsp => lsp.DiscountStartDate)
            .HasColumnName("discount_start_date")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsp => lsp.DiscountEndDate)
            .HasColumnName("discount_end_date")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsp => lsp.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");



        // Relationships
        builder.HasOne(lsp => lsp.LeadSheet)
            .WithOne(ls => ls.Pricing)
            .HasForeignKey<LeadSheetPricing>(lsp => lsp.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_leadsheet_pricing_leadsheet");

        // Indexes
        builder.HasIndex(lsp => lsp.LeadSheetId)
            .HasDatabaseName("ix_leadsheet_pricing_leadsheet_id");

        builder.HasIndex(lsp => new { lsp.LeadSheetId, lsp.EffectiveFrom })
            .HasDatabaseName("ix_leadsheet_pricing_leadsheet_effective");

        builder.HasIndex(lsp => lsp.IsActive)
            .HasDatabaseName("ix_leadsheet_pricing_is_active");

        // Domain events
        builder.Ignore(lsp => lsp.DomainEvents);
    }
}
