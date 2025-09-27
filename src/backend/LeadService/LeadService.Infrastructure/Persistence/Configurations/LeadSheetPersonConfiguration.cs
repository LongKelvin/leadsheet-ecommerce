using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetPersonConfiguration : IEntityTypeConfiguration<LeadSheetPerson>
{
    public void Configure(EntityTypeBuilder<LeadSheetPerson> builder)
    {
        builder.ToTable("leadsheet_people");
        
        // Primary Key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Foreign Keys
        builder.Property(x => x.LeadSheetId)
            .HasColumnName("leadsheet_id")
            .IsRequired();

        builder.Property(x => x.PersonId)
            .HasColumnName("person_id")
            .IsRequired();

        // Relationship Properties
        builder.Property(x => x.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.IsPrimary)
            .HasColumnName("is_primary")
            .IsRequired();

        builder.Property(x => x.ContributionNote)
            .HasColumnName("contribution_note")
            .HasMaxLength(500);

        // Metadata
        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        // Relationships
        builder.HasOne(x => x.LeadSheet)
            .WithMany(x => x.People)
            .HasForeignKey(x => x.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Person)
            .WithMany()
            .HasForeignKey(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(x => new { x.LeadSheetId, x.PersonId, x.Role })
            .IsUnique()
            .HasDatabaseName("ix_leadsheet_people_unique_role");

        builder.HasIndex(x => new { x.LeadSheetId, x.Role, x.IsPrimary })
            .HasDatabaseName("ix_leadsheet_people_role_primary");

        builder.HasIndex(x => new { x.PersonId, x.Role })
            .HasDatabaseName("ix_leadsheet_people_person_role");

        // No domain events in LeadSheetPerson entity to ignore
    }
}