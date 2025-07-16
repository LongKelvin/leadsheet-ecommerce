using FileStorageService.Domain.Entities;

using Microsoft.EntityFrameworkCore;

namespace FileStorageService.Infrastructure.Persistence;

public class FileStorageDbContext(DbContextOptions<FileStorageDbContext> options) : DbContext(options)
{
    public DbSet<FileMetadata> Files { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FileStorageDbContext).Assembly);
    }
}