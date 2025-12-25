using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeadService.Infrastructure.Persistence.Configurations;

public class LeadSheetGenreConfiguration : IEntityTypeConfiguration<LeadSheetGenre>
{
    public void Configure(EntityTypeBuilder<LeadSheetGenre> builder)
    {
        builder.ToTable("leadsheet_genres");
        
        // Primary Key
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Foreign Keys
        builder.Property(x => x.LeadSheetId)
            .HasColumnName("leadsheet_id")
            .IsRequired();

        builder.Property(x => x.GenreId)
            .HasColumnName("genre_id")
            .IsRequired();

        // Relationship Properties
        builder.Property(x => x.IsPrimary)
            .HasColumnName("is_primary")
            .IsRequired();

        builder.Property(x => x.DisplayOrder)
            .HasColumnName("display_order")
            .IsRequired();

        // Metadata
        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        // Relationships
        builder.HasOne(x => x.LeadSheet)
            .WithMany(x => x.Genres)
            .HasForeignKey(x => x.LeadSheetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Genre)
            .WithMany()
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(x => new { x.LeadSheetId, x.GenreId })
            .IsUnique()
            .HasDatabaseName("ix_leadsheet_genres_unique");

        builder.HasIndex(x => new { x.LeadSheetId, x.IsPrimary })
            .HasDatabaseName("ix_leadsheet_genres_primary");

        builder.HasIndex(x => x.GenreId)
            .HasDatabaseName("ix_leadsheet_genres_genre_id");

        builder.HasIndex(x => new { x.LeadSheetId, x.DisplayOrder })
            .HasDatabaseName("ix_leadsheet_genres_display_order");

        // Ignore domain events
        builder.Ignore(x => x.DomainEvents);
    }
}