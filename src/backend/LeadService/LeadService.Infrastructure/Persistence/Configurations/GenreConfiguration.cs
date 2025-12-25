using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.ToTable("genres");
        
        // Primary Key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Basic Information
        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(500);

        builder.Property(x => x.DisplayOrder)
            .HasColumnName("display_order")
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        // Hierarchical relationship
        builder.Property(x => x.ParentGenreId)
            .HasColumnName("parent_genre_id");

        builder.HasOne(x => x.ParentGenre)
            .WithMany(x => x.SubGenres)
            .HasForeignKey(x => x.ParentGenreId)
            .OnDelete(DeleteBehavior.Restrict);

        // Metadata
        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.Name)
            .IsUnique()
            .HasDatabaseName("ix_genres_name_unique");

        builder.HasIndex(x => x.ParentGenreId)
            .HasDatabaseName("ix_genres_parent_genre_id");

        builder.HasIndex(x => new { x.IsActive, x.DisplayOrder })
            .HasDatabaseName("ix_genres_active_display_order");

        builder.HasIndex(x => new { x.ParentGenreId, x.DisplayOrder })
            .HasDatabaseName("ix_genres_parent_display_order");

        // Ignore domain events
        builder.Ignore(x => x.DomainEvents);
    }
}