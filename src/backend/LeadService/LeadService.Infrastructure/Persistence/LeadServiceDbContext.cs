using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Persistence;

public class LeadServiceDbContext(DbContextOptions<LeadServiceDbContext> options) : DbContext(options)
{
    // Main entities
    public DbSet<LeadSheet> LeadSheets { get; set; } = null!;
    
    // Reference/Lookup entities
    public DbSet<Person> People { get; set; } = null!;
    public DbSet<Genre> Genres { get; set; } = null!;
    public DbSet<MusicalKey> MusicalKeys { get; set; } = null!;
    public DbSet<Tag> Tags { get; set; } = null!;
    
    // Junction/Relationship entities
    public DbSet<LeadSheetPerson> LeadSheetPeople { get; set; } = null!;
    public DbSet<LeadSheetGenre> LeadSheetGenres { get; set; } = null!;
    public DbSet<LeadSheetTag> LeadSheetTags { get; set; } = null!;
    
    // Associated entities
    public DbSet<LeadSheetFile> LeadSheetFiles { get; set; } = null!;
    public DbSet<LeadSheetPricing> LeadSheetPricing { get; set; } = null!;
    public DbSet<LeadSheetStatistics> LeadSheetStatistics { get; set; } = null!;
    public DbSet<LeadSheetCopyright> LeadSheetCopyright { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Apply all configurations from the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LeadServiceDbContext).Assembly);
    }
}