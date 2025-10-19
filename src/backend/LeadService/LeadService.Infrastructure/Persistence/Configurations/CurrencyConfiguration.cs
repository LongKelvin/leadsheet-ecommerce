using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core configuration for Currency entity
/// Defines table structure, constraints, and indexes for currency master data
/// </summary>
public class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        // Table configuration
        builder.ToTable("currencies");

        // Primary key
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedNever(); // We generate GUIDs in domain

        // Currency code (ISO 4217)
        builder.Property(c => c.Code)
            .HasColumnName("code")
            .HasMaxLength(3)
            .IsRequired();

        builder.HasIndex(c => c.Code)
            .IsUnique()
            .HasDatabaseName("idx_currencies_code");

        // Currency name
        builder.Property(c => c.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        // Currency symbol
        builder.Property(c => c.Symbol)
            .HasColumnName("symbol")
            .HasMaxLength(10)
            .IsRequired();

        // Decimal places
        builder.Property(c => c.DecimalPlaces)
            .HasColumnName("decimal_places")
            .IsRequired()
            .HasDefaultValue(2);

        // Active status
        builder.Property(c => c.IsActive)
            .HasColumnName("is_active")
            .IsRequired()
            .HasDefaultValue(true);

        // Audit fields
        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        // Indexes for performance
        builder.HasIndex(c => c.IsActive)
            .HasDatabaseName("idx_currencies_is_active");

        builder.HasIndex(c => c.Name)
            .HasDatabaseName("idx_currencies_name");
    }
}