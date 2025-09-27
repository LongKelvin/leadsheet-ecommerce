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

        // Configure Money as owned entity
        builder.OwnsOne(x => x.Price, priceBuilder =>
        {
            priceBuilder.Property(p => p.Amount)
                .HasColumnName("price_amount")
                .HasPrecision(10, 2)
                .IsRequired();

            priceBuilder.Property(p => p.Currency)
                .HasColumnName("price_currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        // Business Properties
        builder.Property(x => x.IsPublished)
            .HasColumnName("is_published")
            .HasDefaultValue(false);

        builder.Property(x => x.LicenseType)
            .HasColumnName("license_type")
            .HasConversion<int>()
            .IsRequired();

        // Files & Media - Configure as owned entities
        builder.OwnsOne(x => x.MainFile, fileBuilder =>
        {
            fileBuilder.Property(f => f.FileId)
                .HasColumnName("main_file_id");
            
            fileBuilder.Property(f => f.ObjectKey)
                .HasColumnName("main_file_object_key")
                .HasMaxLength(500);
            
            fileBuilder.Property(f => f.Url)
                .HasColumnName("main_file_url")
                .HasMaxLength(500);
            
            fileBuilder.Property(f => f.ContentType)
                .HasColumnName("main_file_content_type")
                .HasMaxLength(100);
            
            fileBuilder.Property(f => f.FileSize)
                .HasColumnName("main_file_size");
        });

        builder.OwnsOne(x => x.AudioPreview, fileBuilder =>
        {
            fileBuilder.Property(f => f.FileId)
                .HasColumnName("audio_preview_id");
            
            fileBuilder.Property(f => f.ObjectKey)
                .HasColumnName("audio_preview_object_key")
                .HasMaxLength(500);
            
            fileBuilder.Property(f => f.Url)
                .HasColumnName("audio_preview_url")
                .HasMaxLength(500);
            
            fileBuilder.Property(f => f.ContentType)
                .HasColumnName("audio_preview_content_type")
                .HasMaxLength(100);
            
            fileBuilder.Property(f => f.FileSize)
                .HasColumnName("audio_preview_size");
        });

        builder.OwnsOne(x => x.Thumbnail, fileBuilder =>
        {
            fileBuilder.Property(f => f.FileId)
                .HasColumnName("thumbnail_id");
            
            fileBuilder.Property(f => f.ObjectKey)
                .HasColumnName("thumbnail_object_key")
                .HasMaxLength(500);
            
            fileBuilder.Property(f => f.Url)
                .HasColumnName("thumbnail_url")
                .HasMaxLength(500);
            
            fileBuilder.Property(f => f.ContentType)
                .HasColumnName("thumbnail_content_type")
                .HasMaxLength(100);
            
            fileBuilder.Property(f => f.FileSize)
                .HasColumnName("thumbnail_size");
        });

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

        // Ignore domain events - they're not persisted
        builder.Ignore(x => x.DomainEvents);
        
        // Ignore computed properties
        builder.Ignore(x => x.IsFree);
        builder.Ignore(x => x.HasMainFile);
        builder.Ignore(x => x.HasAudioPreview);
        builder.Ignore(x => x.HasThumbnail);
        builder.Ignore(x => x.IsComplete);
        builder.Ignore(x => x.CanBePublished);
    }
}