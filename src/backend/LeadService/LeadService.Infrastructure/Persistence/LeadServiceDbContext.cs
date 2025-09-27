using LeadService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Persistence;

public class LeadServiceDbContext(DbContextOptions<LeadServiceDbContext> options) : DbContext(options)
{
    public DbSet<LeadSheet> LeadSheets { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Apply all configurations from the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LeadServiceDbContext).Assembly);
    }
}