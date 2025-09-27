using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
using LeadService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetConfiguration : IEntityTypeConfiguration<LeadSheet>
{
    public void Configure(EntityTypeBuilder<LeadSheet> builder)
    {
        builder.ToTable("leadsheets");
        
        // Primary Key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Basic Information
        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Composer)
            .HasColumnName("composer")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Arranger)
            .HasColumnName("arranger")
            .HasMaxLength(100);

        builder.Property(x => x.Lyricist)
            .HasColumnName("lyricist")
            .HasMaxLength(100);

        // Musical Properties
        builder.Property(x => x.Genre)
            .HasColumnName("genre")
            .HasConversion<int>()
            .IsRequired();

        // Configure MusicalKey as owned entity
        builder.OwnsOne(x => x.KeySignature, keyBuilder =>
        {
            keyBuilder.Property(k => k.Value)
                .HasColumnName("key_signature")
                .HasMaxLength(20)
                .IsRequired();
        });

        builder.Property(x => x.Tempo)
            .HasColumnName("tempo");

        builder.Property(x => x.TimeSignature)
            .HasColumnName("time_signature")
            .HasMaxLength(10);

        builder.Property(x => x.Difficulty)
            .HasColumnName("difficulty")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.DurationSeconds)
            .HasColumnName("duration_seconds");

        // Content & Description
        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(2000);

        builder.Property(x => x.ChordProgression)
            .HasColumnName("chord_progression")
            .HasMaxLength(1000);

        builder.Property(x => x.Form)
            .HasColumnName("form")
            .HasMaxLength(100);

        // Configure FlexiblePricing as owned entity (replaces old Price)
        builder.OwnsOne(x => x.Pricing, pricingBuilder =>
        {
            pricingBuilder.Property(p => p.BasePrice)
                .HasColumnName("base_price")
                .HasPrecision(10, 2)
                .IsRequired();

            pricingBuilder.Property(p => p.Currency)
                .HasColumnName("currency")
                .HasMaxLength(3)
                .IsRequired();
                
            pricingBuilder.Property(p => p.DiscountPrice)
                .HasColumnName("discount_price")
                .HasPrecision(10, 2);
                
            pricingBuilder.Property(p => p.DiscountValidFrom)
                .HasColumnName("discount_valid_from");
                
            pricingBuilder.Property(p => p.DiscountValidTo)
                .HasColumnName("discount_valid_to");
                
            pricingBuilder.Property(p => p.DiscountReason)
                .HasColumnName("discount_reason")
                .HasMaxLength(200);
        });

        // New E-commerce Properties
        builder.Property(x => x.Visibility)
            .HasColumnName("visibility")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Category)
            .HasColumnName("category")
            .HasConversion<int>()
            .IsRequired();

        // Business Properties
        builder.Property(x => x.IsPublished)
            .HasColumnName("is_published")
            .HasDefaultValue(false);

        builder.Property(x => x.LicenseType)
            .HasColumnName("license_type")
            .HasConversion<int>()
            .IsRequired();

        // Preview System
        builder.Property(x => x.PreviewPageCount)
            .HasColumnName("preview_page_count");

        builder.Property(x => x.PreviewDurationSeconds)
            .HasColumnName("preview_duration_seconds");

        // Copyright & Legal
        builder.Property(x => x.CopyrightNotice)
            .HasColumnName("copyright_notice")
            .HasMaxLength(500);

        builder.Property(x => x.Publisher)
            .HasColumnName("publisher")
            .HasMaxLength(200);

        builder.Property(x => x.PublicationYear)
            .HasColumnName("publication_year");

        builder.Property(x => x.IsPublicDomain)
            .HasColumnName("is_public_domain")
            .HasDefaultValue(false);

        // Tags as JSON
        builder.Property("_tags")
            .HasColumnName("tags")
            .HasColumnType("jsonb");

        // File collections will be handled by a separate FileReference table
        // For now, ignore the file collections until we implement proper mapping
        builder.Ignore(x => x.Files);
        builder.Ignore(x => x.HasMainFile);
        builder.Ignore(x => x.HasPdfPreview);
        builder.Ignore(x => x.HasAudioPreview);
        builder.Ignore(x => x.HasAnyPreview);

        // Ownership & Metadata
        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.Version)
            .HasColumnName("version")
            .HasDefaultValue(1);

        // Statistics
        builder.Property(x => x.DownloadCount)
            .HasColumnName("download_count")
            .HasDefaultValue(0);

        builder.Property(x => x.ViewCount)
            .HasColumnName("view_count")
            .HasDefaultValue(0);

        builder.Property(x => x.AverageRating)
            .HasColumnName("average_rating")
            .HasPrecision(3, 2)
            .HasDefaultValue(0.0m);

        builder.Property(x => x.RatingCount)
            .HasColumnName("rating_count")
            .HasDefaultValue(0);

        // Indexes for better query performance
        builder.HasIndex(x => x.Title)
            .HasDatabaseName("IX_leadsheets_title");

        builder.HasIndex(x => x.Composer)
            .HasDatabaseName("IX_leadsheets_composer");

        builder.HasIndex(x => x.Genre)
            .HasDatabaseName("IX_leadsheets_genre");

        builder.HasIndex(x => x.Difficulty)
            .HasDatabaseName("IX_leadsheets_difficulty");

        builder.HasIndex(x => x.IsPublished)
            .HasDatabaseName("IX_leadsheets_is_published");

        builder.HasIndex(x => x.CreatedBy)
            .HasDatabaseName("IX_leadsheets_created_by");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_leadsheets_created_at");

        // Add new e-commerce indexes
        builder.HasIndex(x => x.Category)
            .HasDatabaseName("IX_leadsheets_category");

        builder.HasIndex(x => x.Visibility)
            .HasDatabaseName("IX_leadsheets_visibility");

        // Ignore domain events - they're not persisted
        builder.Ignore(x => x.DomainEvents);
        
        // Ignore computed properties from enhanced domain model
        builder.Ignore(x => x.IsFree); // Computed from Pricing.IsFree
        builder.Ignore(x => x.Files);
        builder.Ignore(x => x.HasMainFile);
        builder.Ignore(x => x.HasPdfPreview);
        builder.Ignore(x => x.HasAudioPreview);
        builder.Ignore(x => x.HasAnyPreview);
        builder.Ignore(x => x.IsComplete);
        builder.Ignore(x => x.CanBePublished);
        builder.Ignore(x => x.CanBeSold);
    }
}