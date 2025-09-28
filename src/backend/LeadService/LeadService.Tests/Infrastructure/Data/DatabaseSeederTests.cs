using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using LeadService.Infrastructure.Data;
using LeadService.Infrastructure.Persistence;
using Xunit;

namespace LeadService.Tests.Infrastructure.Data;

/// <summary>
/// Unit tests for DatabaseSeeder to verify seeded data exists
/// </summary>
public class DatabaseSeederTests : IDisposable
{
    private readonly LeadServiceDbContext _context;
    private readonly DatabaseSeeder _seeder;
    private readonly ServiceProvider _serviceProvider;

    public DatabaseSeederTests()
    {
        // Setup in-memory database for testing
        var services = new ServiceCollection();
        
        services.AddDbContext<LeadServiceDbContext>(options =>
            options.UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()));
        
        services.AddLogging(builder => builder.AddConsole());
        
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AllowSeedDataAtStartUp"] = "true"
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        _serviceProvider = services.BuildServiceProvider();
        _context = _serviceProvider.GetRequiredService<LeadServiceDbContext>();
        
        var logger = _serviceProvider.GetRequiredService<ILogger<DatabaseSeeder>>();
        _seeder = new DatabaseSeeder(_context, configuration, logger);
    }

    [Fact]
    public async Task SeedAsync_ShouldSeedAllCoreEntities()
    {
        // Act
        await _seeder.SeedAsync();

        // Assert - Verify that all core entities have been seeded
        Assert.True(await _context.Genres.AnyAsync(), "Genres should be seeded");
        Assert.True(await _context.MusicalKeys.AnyAsync(), "Musical keys should be seeded");
        Assert.True(await _context.People.AnyAsync(), "People should be seeded");
        Assert.True(await _context.Tags.AnyAsync(), "Tags should be seeded");
    }

    [Fact]
    public async Task SeedAsync_ShouldSeedExpectedGenreCount()
    {
        // Act
        await _seeder.SeedAsync();

        // Assert
        var genreCount = await _context.Genres.CountAsync();
        Assert.True(genreCount >= 12, $"Should seed at least 12 main genres, but found {genreCount}");
        
        // Verify specific genres exist
        var jazzGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == "Jazz");
        Assert.NotNull(jazzGenre);
        
        var classicalGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == "Classical");
        Assert.NotNull(classicalGenre);
        
        var bluesGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == "Blues");
        Assert.NotNull(bluesGenre);
    }

    [Fact]
    public async Task SeedAsync_ShouldSeedMajorAndMinorKeys()
    {
        // Act
        await _seeder.SeedAsync();

        // Assert
        var majorKeys = await _context.MusicalKeys.Where(mk => mk.Mode == "Major").CountAsync();
        var minorKeys = await _context.MusicalKeys.Where(mk => mk.Mode == "Minor").CountAsync();
        
        Assert.True(majorKeys >= 14, $"Should seed at least 14 major keys, but found {majorKeys}");
        Assert.True(minorKeys >= 14, $"Should seed at least 14 minor keys, but found {minorKeys}");
        
        // Verify specific keys exist
        var cMajor = await _context.MusicalKeys.FirstOrDefaultAsync(mk => mk.Name == "C Major");
        Assert.NotNull(cMajor);
        Assert.Equal(0, cMajor.SharpsFlats);
        
        var aMinor = await _context.MusicalKeys.FirstOrDefaultAsync(mk => mk.Name == "A Minor");
        Assert.NotNull(aMinor);
        Assert.Equal(0, aMinor.SharpsFlats);
    }

    [Fact]
    public async Task SeedAsync_ShouldSeedFamousMusicians()
    {
        // Act
        await _seeder.SeedAsync();

        // Assert
        var personCount = await _context.People.CountAsync();
        Assert.True(personCount >= 20, $"Should seed at least 20 famous musicians, but found {personCount}");
        
        // Verify specific musicians exist
        var dukeEllington = await _context.People.FirstOrDefaultAsync(p => p.Name == "Duke Ellington");
        Assert.NotNull(dukeEllington);
        Assert.Equal("American", dukeEllington.Nationality);
        Assert.True(dukeEllington.IsDeceased);
        
        var bach = await _context.People.FirstOrDefaultAsync(p => p.Name == "Johann Sebastian Bach");
        Assert.NotNull(bach);
        Assert.Equal("German", bach.Nationality);
        Assert.Equal(1685, bach.BirthYear);
        Assert.Equal(1750, bach.DeathYear);
        
        var stevieWonder = await _context.People.FirstOrDefaultAsync(p => p.Name == "Stevie Wonder");
        Assert.NotNull(stevieWonder);
        Assert.False(stevieWonder.IsDeceased);
    }

    [Fact]
    public async Task SeedAsync_ShouldSeedCommonTags()
    {
        // Act
        await _seeder.SeedAsync();

        // Assert
        var tagCount = await _context.Tags.CountAsync();
        Assert.True(tagCount >= 40, $"Should seed at least 40 tags, but found {tagCount}");
        
        // Verify specific skill level tags exist
        var beginnerTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == "beginner");
        Assert.NotNull(beginnerTag);
        
        var intermediateTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == "intermediate");
        Assert.NotNull(intermediateTag);
        
        var advancedTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == "advanced");
        Assert.NotNull(advancedTag);
        
        // Verify style tags exist
        var swingTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == "swing");
        Assert.NotNull(swingTag);
        
        var balladTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == "ballad");
        Assert.NotNull(balladTag);
        
        var standardTag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == "standard");
        Assert.NotNull(standardTag);
    }

    [Fact]
    public async Task SeedAsync_ShouldBeIdempotent()
    {
        // Act - Run seeding twice
        await _seeder.SeedAsync();
        var firstRunGenreCount = await _context.Genres.CountAsync();
        var firstRunKeyCount = await _context.MusicalKeys.CountAsync();
        var firstRunPersonCount = await _context.People.CountAsync();
        var firstRunTagCount = await _context.Tags.CountAsync();

        await _seeder.SeedAsync(); // Second run
        
        // Assert - Counts should remain the same (idempotent)
        Assert.Equal(firstRunGenreCount, await _context.Genres.CountAsync());
        Assert.Equal(firstRunKeyCount, await _context.MusicalKeys.CountAsync());
        Assert.Equal(firstRunPersonCount, await _context.People.CountAsync());
        Assert.Equal(firstRunTagCount, await _context.Tags.CountAsync());
    }

    [Fact]
    public async Task SeedAsync_ShouldCreateGenreHierarchy()
    {
        // Act
        await _seeder.SeedAsync();

        // Assert - Verify sub-genres have correct parent relationships
        var jazzGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == "Jazz");
        Assert.NotNull(jazzGenre);
        
        var bebopGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == "Bebop");
        Assert.NotNull(bebopGenre);
        Assert.Equal(jazzGenre.Id, bebopGenre.ParentGenreId);
        
        var swingGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == "Swing");
        Assert.NotNull(swingGenre);
        Assert.Equal(jazzGenre.Id, swingGenre.ParentGenreId);
        
        var fusionGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == "Fusion");
        Assert.NotNull(fusionGenre);
        Assert.Equal(jazzGenre.Id, fusionGenre.ParentGenreId);
    }

    public void Dispose()
    {
        _context?.Dispose();
        _serviceProvider?.Dispose();
    }
}