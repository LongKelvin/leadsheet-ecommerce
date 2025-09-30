using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetTagConfiguration : IEntityTypeConfiguration<LeadSheetTag>
{
    public void Configure(EntityTypeBuilder<LeadSheetTag> builder)
    {
        // Table mapping
        builder.ToTable("leadsheet_tags");

        // Primary key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Properties
        builder.Property(x => x.LeadSheetId)
            .HasColumnName("leadsheet_id")
            .IsRequired();

        builder.Property(x => x.TagId)
            .HasColumnName("tag_id")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(x => x.IsSystemGenerated)
            .HasColumnName("is_system_generated")
            .IsRequired();

        builder.Property(x => x.Relevance)
            .HasColumnName("relevance")
            .IsRequired();

        // Relationships
        builder.HasOne(x => x.LeadSheet)
            .WithMany(ls => ls.Tags)
            .HasForeignKey(x => x.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Tag)
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes for performance
        builder.HasIndex(x => x.TagId)
            .HasDatabaseName("ix_leadsheet_tags_tag_id");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("ix_leadsheet_tags_created_at");

        builder.HasIndex(x => x.IsSystemGenerated)
            .HasDatabaseName("ix_leadsheet_tags_system_generated");

        builder.HasIndex(x => x.Relevance)
            .HasDatabaseName("ix_leadsheet_tags_relevance");

        // Unique constraint to prevent duplicate tag assignments
        builder.HasIndex(x => new { x.LeadSheetId, x.TagId })
            .IsUnique()
            .HasDatabaseName("ix_leadsheet_tags_unique");

        // Ignore domain events
        builder.Ignore(x => x.DomainEvents);
    }
}
