using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class MusicalKeyConfiguration : IEntityTypeConfiguration<MusicalKey>
{
    public void Configure(EntityTypeBuilder<MusicalKey> builder)
    {
        builder.ToTable("musical_keys");
        
        // Primary Key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Key Information
        builder.Property(x => x.KeyLetter)
            .HasColumnName("key_letter")
            .HasMaxLength(2)
            .IsRequired();

        builder.Property(x => x.Mode)
            .HasColumnName("mode")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.SharpsFlats)
            .HasColumnName("sharps_flats")
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired()
            .HasDefaultValue(true);

        // Metadata
        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        // Indexes
        builder.HasIndex(x => new { x.KeyLetter, x.Mode })
            .IsUnique()
            .HasDatabaseName("ix_musical_keys_letter_mode_unique");

        builder.HasIndex(x => x.Name)
            .IsUnique()
            .HasDatabaseName("ix_musical_keys_name_unique");

        builder.HasIndex(x => x.SharpsFlats)
            .HasDatabaseName("ix_musical_keys_sharps_flats");


    }
}