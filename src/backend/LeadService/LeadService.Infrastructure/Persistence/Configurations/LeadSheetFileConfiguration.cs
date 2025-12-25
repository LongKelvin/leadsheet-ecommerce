using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetFileConfiguration : IEntityTypeConfiguration<LeadSheetFile>
{
    public void Configure(EntityTypeBuilder<LeadSheetFile> builder)
    {
        // Table mapping
        builder.ToTable("leadsheet_files", "leadservice");

        // Primary key
        builder.HasKey(lsf => lsf.Id)
            .HasName("pk_leadsheet_files");

        builder.Property(lsf => lsf.Id)
            .IsRequired()
            .HasColumnName("id");

        // Properties
        builder.Property(lsf => lsf.LeadSheetId)
            .IsRequired()
            .HasColumnName("leadsheet_id");

        builder.Property(lsf => lsf.FileType)
            .IsRequired()
            .HasMaxLength(50)
            .HasColumnName("file_type")
            .HasConversion<string>();

        builder.Property(lsf => lsf.FileId)
            .IsRequired()
            .HasColumnName("file_id");

        builder.Property(lsf => lsf.ObjectKey)
            .IsRequired()
            .HasMaxLength(500)
            .HasColumnName("object_key");

        builder.Property(lsf => lsf.OriginalFileName)
            .HasMaxLength(255)
            .HasColumnName("original_file_name");

        builder.Property(lsf => lsf.FileSizeBytes)
            .HasColumnName("file_size_bytes");

        builder.Property(lsf => lsf.MimeType)
            .HasMaxLength(100)
            .HasColumnName("mime_type");

        builder.Property(lsf => lsf.UploadCompletedAt)
            .HasColumnName("upload_completed_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsf => lsf.IsActive)
            .IsRequired()
            .HasDefaultValue(true)
            .HasColumnName("is_active");

        builder.Property(lsf => lsf.IsCurrentVersion)
            .IsRequired()
            .HasDefaultValue(true)
            .HasColumnName("is_current_version");

        builder.Property(lsf => lsf.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsf => lsf.UpdatedAt)
            .IsRequired()
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        // Domain Events
        builder.Ignore(lsf => lsf.DomainEvents);

        // Relationships
        builder.HasOne(lsf => lsf.LeadSheet)
            .WithMany(ls => ls.Files)
            .HasForeignKey(lsf => lsf.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_leadsheet_files_leadsheet");

        // Indexes for performance
        builder.HasIndex(lsf => lsf.FileType)
            .HasDatabaseName("idx_leadsheet_files_file_type");

        builder.HasIndex(lsf => lsf.IsActive)
            .HasDatabaseName("idx_leadsheet_files_is_active");

        builder.HasIndex(lsf => lsf.IsCurrentVersion)
            .HasDatabaseName("idx_leadsheet_files_is_current_version");

        builder.HasIndex(lsf => lsf.CreatedAt)
            .HasDatabaseName("idx_leadsheet_files_created_at");

        // Unique constraint for file_id from FileStorageService
        builder.HasIndex(lsf => lsf.FileId)
            .IsUnique()
            .HasDatabaseName("uq_leadsheet_files_file_id");

        // Composite index for efficient queries
        builder.HasIndex(lsf => new { lsf.LeadSheetId, lsf.FileType, lsf.IsActive })
            .HasDatabaseName("idx_leadsheet_files_composite");
    }
}
