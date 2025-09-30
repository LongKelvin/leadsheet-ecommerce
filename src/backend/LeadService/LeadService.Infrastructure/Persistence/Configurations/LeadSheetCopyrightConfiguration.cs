using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetCopyrightConfiguration : IEntityTypeConfiguration<LeadSheetCopyright>
{
    public void Configure(EntityTypeBuilder<LeadSheetCopyright> builder)
    {
        // Table mapping
        builder.ToTable("leadsheet_copyrights", "leadservice");

        // Primary key
        builder.HasKey(lsc => lsc.Id)
            .HasName("pk_leadsheet_copyrights");

        builder.Property(lsc => lsc.Id)
            .IsRequired()
            .HasColumnName("id");

        // Properties
        builder.Property(lsc => lsc.LeadSheetId)
            .IsRequired()
            .HasColumnName("leadsheet_id");

        builder.Property(lsc => lsc.CopyrightNotice)
            .HasMaxLength(500)
            .HasColumnName("copyright_notice");

        builder.Property(lsc => lsc.Publisher)
            .HasMaxLength(255)
            .HasColumnName("publisher");

        builder.Property(lsc => lsc.PublicationYear)
            .HasColumnName("publication_year");

        builder.Property(lsc => lsc.IsPublicDomain)
            .IsRequired()
            .HasDefaultValue(false)
            .HasColumnName("is_public_domain");

        builder.Property(lsc => lsc.CopyrightHolder)
            .HasMaxLength(255)
            .HasColumnName("copyright_holder");

        builder.Property(lsc => lsc.RightsInfo)
            .HasMaxLength(1000)
            .HasColumnName("rights_info");

        builder.Property(lsc => lsc.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(lsc => lsc.UpdatedAt)
            .IsRequired()
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");

        // Domain Events
        builder.Ignore(lsc => lsc.DomainEvents);

        // Relationships
        builder.HasOne(lsc => lsc.LeadSheet)
            .WithOne(ls => ls.Copyright)
            .HasForeignKey<LeadSheetCopyright>(lsc => lsc.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_leadsheet_copyrights_leadsheet");

        // Indexes
        builder.HasIndex(lsc => lsc.IsPublicDomain)
            .HasDatabaseName("idx_leadsheet_copyrights_public_domain");

        builder.HasIndex(lsc => lsc.PublicationYear)
            .HasDatabaseName("idx_leadsheet_copyrights_publication_year");

        builder.HasIndex(lsc => lsc.Publisher)
            .HasDatabaseName("idx_leadsheet_copyrights_publisher");

        // Unique constraint - one copyright record per leadsheet
        builder.HasIndex(lsc => lsc.LeadSheetId)
            .IsUnique()
            .HasDatabaseName("uq_leadsheet_copyrights_leadsheet_id");
    }
}