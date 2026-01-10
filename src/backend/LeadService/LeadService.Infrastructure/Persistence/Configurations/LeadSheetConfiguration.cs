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
        // Table mapping
        builder.ToTable("leadsheets", "leadservice");
        
        // Primary Key
        builder.HasKey(x => x.Id)
            .HasName("pk_leadsheets");

        builder.Property(x => x.Id)
            .IsRequired()
            .HasColumnName("id");

        // Basic Information
        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200)
            .HasColumnName("title");

        builder.Property(x => x.Description)
            .HasMaxLength(2000)
            .HasColumnName("description");

        // Musical Properties - now using foreign keys to normalized entities
        builder.Property(x => x.MusicalKeyId)
            .HasColumnName("musical_key_id");

        builder.Property(x => x.Tempo)
            .HasColumnName("tempo");

        builder.Property(x => x.TimeSignature)
            .HasMaxLength(10)
            .HasColumnName("time_signature");

        builder.Property(x => x.Difficulty)
            .IsRequired()
            .HasConversion<int>()
            .HasColumnName("difficulty");

        builder.Property(x => x.DurationSeconds)
            .HasColumnName("duration_seconds");

        builder.Property(x => x.ChordProgression)
            .HasMaxLength(1000)
            .HasColumnName("chord_progression");

        builder.Property(x => x.Form)
            .HasMaxLength(100)
            .HasColumnName("form");

        // Visibility & Access Control
        builder.Property(x => x.Visibility)
            .IsRequired()
            .HasConversion<int>()
            .HasColumnName("visibility");

        builder.Property(x => x.IsPublished)
            .IsRequired()
            .HasDefaultValue(false)
            .HasColumnName("is_published");

        builder.Property(x => x.LicenseType)
            .IsRequired()
            .HasConversion<int>()
            .HasColumnName("license_type");

        // Status for Draft workflow
        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasColumnName("status")
            .HasDefaultValue(LeadSheetStatus.Draft);

        // Preview System
        builder.Property(x => x.PreviewPageCount)
            .HasColumnName("preview_page_count");

        builder.Property(x => x.PreviewDurationSeconds)
            .HasColumnName("preview_duration_seconds");

        // Thumbnail and Preview URLs (for SheetImageService integration)
        builder.Property(x => x.ThumbnailFileId)
            .HasColumnName("thumbnail_file_id");

        builder.Property(x => x.ThumbnailObjectKey)
            .HasMaxLength(500)
            .HasColumnName("thumbnail_object_key");

        builder.Property(x => x.ThumbnailUrl)
            .HasMaxLength(1000)
            .HasColumnName("thumbnail_url");

        // Main File URLs (direct access optimization)
        builder.Property(x => x.MainFileFileId)
            .HasColumnName("main_file_file_id");

        builder.Property(x => x.MainFileObjectKey)
            .HasMaxLength(500)
            .HasColumnName("main_file_object_key");

        builder.Property(x => x.MainFileUrl)
            .HasMaxLength(1000)
            .HasColumnName("main_file_url");

        // Audio Preview URLs (direct access optimization)
        builder.Property(x => x.AudioPreviewFileId)
            .HasColumnName("audio_preview_file_id");

        builder.Property(x => x.AudioPreviewObjectKey)
            .HasMaxLength(500)
            .HasColumnName("audio_preview_object_key");

        builder.Property(x => x.AudioPreviewUrl)
            .HasMaxLength(1000)
            .HasColumnName("audio_preview_url");

        builder.Property("_previewUrls")
            .HasColumnName("preview_urls")
            .HasColumnType("jsonb");

        builder.Property("_previewObjectKeys")
            .HasColumnName("preview_object_keys")
            .HasColumnType("jsonb");

        // Foreign Keys for related entities
        builder.Property(x => x.PricingId)
            .HasColumnName("pricing_id");

        builder.Property(x => x.StatisticsId)
            .HasColumnName("statistics_id");

        builder.Property(x => x.CopyrightId)
            .HasColumnName("copyright_id");

        // Ownership & Metadata
        builder.Property(x => x.CreatedBy)
            .IsRequired()
            .HasColumnName("created_by");

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.Version)
            .IsRequired()
            .HasDefaultValue(1)
            .HasColumnName("version")
            .IsConcurrencyToken();

        // Relationships to normalized entities
        builder.HasOne(x => x.MusicalKey)
            .WithMany()
            .HasForeignKey(x => x.MusicalKeyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_leadsheets_musical_key");

        // Navigation properties to junction tables
        builder.HasMany(x => x.People)
            .WithOne(lsp => lsp.LeadSheet)
            .HasForeignKey(lsp => lsp.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Genres)
            .WithOne(lsg => lsg.LeadSheet)
            .HasForeignKey(lsg => lsg.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Tags)
            .WithOne(lst => lst.LeadSheet)
            .HasForeignKey(lst => lst.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Files)
            .WithOne(lsf => lsf.LeadSheet)
            .HasForeignKey(lsf => lsf.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Files)
            .WithOne(lsf => lsf.LeadSheet)
            .HasForeignKey(lsf => lsf.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        // One-to-one relationships
        builder.HasOne(x => x.Pricing)
            .WithOne(lsp => lsp.LeadSheet)
            .HasForeignKey<LeadSheetPricing>(lsp => lsp.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Statistics)
            .WithOne(lss => lss.LeadSheet)
            .HasForeignKey<LeadSheetStatistics>(lss => lss.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Copyright)
            .WithOne(lsc => lsc.LeadSheet)
            .HasForeignKey<LeadSheetCopyright>(lsc => lsc.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes for performance
        builder.HasIndex(x => x.Title)
            .HasDatabaseName("idx_leadsheets_title");

        builder.HasIndex(x => x.MusicalKeyId)
            .HasDatabaseName("idx_leadsheets_musical_key_id");

        builder.HasIndex(x => x.Difficulty)
            .HasDatabaseName("idx_leadsheets_difficulty");

        builder.HasIndex(x => x.Visibility)
            .HasDatabaseName("idx_leadsheets_visibility");

        builder.HasIndex(x => x.IsPublished)
            .HasDatabaseName("idx_leadsheets_is_published");

        builder.HasIndex(x => x.CreatedBy)
            .HasDatabaseName("idx_leadsheets_created_by");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("idx_leadsheets_created_at");

        builder.HasIndex(x => x.UpdatedAt)
            .HasDatabaseName("idx_leadsheets_updated_at");

        // Composite indexes for complex queries
        builder.HasIndex(x => new { x.IsPublished, x.Visibility })
            .HasDatabaseName("idx_leadsheets_published_visibility");

        builder.HasIndex(x => new { x.CreatedBy, x.IsPublished })
            .HasDatabaseName("idx_leadsheets_created_by_published");

        // Ignore domain events - they're not persisted
        builder.Ignore(x => x.DomainEvents);
        
        // Ignore computed properties that are now derived from normalized entities
        builder.Ignore(x => x.PrimaryComposer);    // Now derived from People collection
        builder.Ignore(x => x.PrimaryArranger);    // Now derived from People collection  
        builder.Ignore(x => x.PrimaryLyricist);    // Now derived from People collection
        builder.Ignore(x => x.PrimaryGenre);       // Now computed from Genres collection
        builder.Ignore(x => x.MainFile);           // Now computed from Files collection
        builder.Ignore(x => x.AudioPreview);       // Now computed from Files collection
        builder.Ignore(x => x.PdfPreview);         // Now computed from Files collection
        builder.Ignore(x => x.Thumbnail);          // Now computed from Files collection
        builder.Ignore(x => x.HasPdfPreview);      // Now computed from Files collection
        builder.Ignore(x => x.HasAudioPreview);    // Now computed from Files collection
        builder.Ignore(x => x.CurrentPrice);       // Now computed from Pricing relationship
        builder.Ignore(x => x.IsFree);             // Now computed from Pricing relationship
        builder.Ignore(x => x.HasDiscount);        // Now computed from Pricing relationship
        builder.Ignore(x => x.IsPublic);           // Computed property
        builder.Ignore(x => x.IsDraft);            // Computed property
        builder.Ignore(x => x.PreviewUrls);        // Readonly wrapper for _previewUrls
        builder.Ignore(x => x.PreviewObjectKeys);  // Readonly wrapper for _previewObjectKeys
    }
}