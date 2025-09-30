// Ignore Spelling: Metadata

using FileStorageService.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileStorageService.Infrastructure.Persistence.Configurations;

public class FileMetadataConfiguration : IEntityTypeConfiguration<FileMetadata>
{
    public void Configure(EntityTypeBuilder<FileMetadata> builder)
    {
        builder.HasKey(f => f.FileId);
        builder.Property(f => f.Name).IsRequired();
        builder.Property(f => f.Path).IsRequired();
        builder.Property(f => f.ContentType).IsRequired();
        builder.Property(f => f.Size).IsRequired();
        builder.Property(f => f.OwnerId).IsRequired();
        builder.Property(f => f.CreatedAt).IsRequired();
        builder.Property(f => f.SharedUserIds).HasColumnType("jsonb");
        builder.Property(f => f.Permissions).HasColumnType("jsonb");
        builder.Property(f => f.Tags).HasColumnType("jsonb");
        builder.Property(f => f.LeadSheetId).IsRequired(false);

        builder.Property(f => f.CompletedAt).IsRequired(false);
        builder.Property(f => f.IsUploadCompleted).IsRequired().HasDefaultValue(false);
        builder.Property(f => f.LastAccessedAt).IsRequired(false);
        builder.Property(f => f.Expiration).IsRequired(false);
    }
}