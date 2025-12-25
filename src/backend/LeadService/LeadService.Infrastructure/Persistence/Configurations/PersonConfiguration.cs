using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("people");
        
        // Primary Key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Basic Information
        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Bio)
            .HasColumnName("bio")
            .HasMaxLength(2000);

        builder.Property(x => x.Nationality)
            .HasColumnName("nationality")
            .HasMaxLength(100);

        builder.Property(x => x.BirthYear)
            .HasColumnName("birth_year");

        builder.Property(x => x.DeathYear)
            .HasColumnName("death_year");

        builder.Property(x => x.Website)
            .HasColumnName("website")
            .HasMaxLength(500);

        // Role Properties
        builder.Property(x => x.IsComposer)
            .HasColumnName("is_composer")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.IsArranger)
            .HasColumnName("is_arranger")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.IsProducer)
            .HasColumnName("is_producer")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired()
            .HasDefaultValue(true);

        // Metadata
        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.Name)
            .HasDatabaseName("ix_people_name");

        builder.HasIndex(x => x.Nationality)
            .HasDatabaseName("ix_people_nationality");

        builder.HasIndex(x => new { x.BirthYear, x.DeathYear })
            .HasDatabaseName("ix_people_birth_death_years");

        // Ignore domain events
        builder.Ignore(x => x.DomainEvents);
    }
}