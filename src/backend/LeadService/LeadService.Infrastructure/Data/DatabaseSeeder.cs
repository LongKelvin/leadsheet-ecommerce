using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

using LeadService.Domain.Entities;
using LeadService.Infrastructure.Persistence;

namespace LeadService.Infrastructure.Data;

/// <summary>
/// Database seeder for LeadService core reference data
/// Seeds essential data to avoid hardcoded IDs throughout the application
/// </summary>
public class DatabaseSeeder
{
    private readonly LeadServiceDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        LeadServiceDbContext context,
        IConfiguration configuration,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        _logger.LogInformation("Starting LeadService database seeding...");

        await CurrencySeeder.SeedCurrenciesAsync(_context);
        await SeedMusicGenresAsync();
        await SeedMusicalKeysAsync();
        await SeedPeopleAsync();
        await SeedTagsAsync();

        await _context.SaveChangesAsync();
        _logger.LogInformation("LeadService database seeding completed.");
    }

    

    private async Task SeedMusicGenresAsync()
    {
        _logger.LogInformation("Seeding music genres...");

        if (await _context.Genres.AnyAsync())
        {
            _logger.LogInformation("Genres already exist, skipping seeding.");
            return;
        }

        var genres = new[]
        {
            // Main genres with hierarchical relationships
            Genre.Create("Jazz", "American musical style characterized by swing, blue notes, complex chords, and improvisation", displayOrder: 1),
            Genre.Create("Classical", "Traditional Western art music with formal structures", displayOrder: 2),
            Genre.Create("Blues", "Musical genre and musical form originated in Deep South", displayOrder: 3),
            Genre.Create("Rock", "Popular music genre that originated in 1950s", displayOrder: 4),
            Genre.Create("Pop", "Mainstream popular music accessible to general public", displayOrder: 5),
            Genre.Create("Folk", "Traditional music passed down through generations", displayOrder: 6),
            Genre.Create("Country", "American popular music genre originating in rural Southern US", displayOrder: 7),
            Genre.Create("R&B", "Rhythm and blues, combining jazz, gospel, and blues", displayOrder: 8),
            Genre.Create("Funk", "Music genre that originated in African-American communities", displayOrder: 9),
            Genre.Create("Latin", "Music originating from Latin America and Spain", displayOrder: 10),
            Genre.Create("World", "Music from diverse cultures and traditions", displayOrder: 11),
            Genre.Create("Electronic", "Music using electronic instruments and technology", displayOrder: 12)
        };

        _context.Genres.AddRange(genres);
        await _context.SaveChangesAsync();

        // Add sub-genres with parent relationships
        var jazzGenre = await _context.Genres.FirstAsync(g => g.Name == "Jazz");
        var classicalGenre = await _context.Genres.FirstAsync(g => g.Name == "Classical");
        var rockGenre = await _context.Genres.FirstAsync(g => g.Name == "Rock");
        var latinGenre = await _context.Genres.FirstAsync(g => g.Name == "Latin");

        var subGenres = new[]
        {
            // Jazz sub-genres
            Genre.Create("Bebop", "Complex jazz style with fast tempos and intricate melodies", jazzGenre.Id, 1),
            Genre.Create("Swing", "Jazz style with strong rhythm section and dancing beat", jazzGenre.Id, 2),
            Genre.Create("Cool Jazz", "Relaxed, subdued jazz style", jazzGenre.Id, 3),
            Genre.Create("Hard Bop", "Extension of bebop with blues and gospel influences", jazzGenre.Id, 4),
            Genre.Create("Free Jazz", "Avant-garde jazz with less structured compositions", jazzGenre.Id, 5),
            Genre.Create("Fusion", "Jazz combined with rock, funk, and world music", jazzGenre.Id, 6),
            
            // Classical sub-genres
            Genre.Create("Baroque", "Ornate classical music from 1600-1750", classicalGenre.Id, 1),
            Genre.Create("Romantic", "Expressive classical music from 1800-1900", classicalGenre.Id, 2),
            Genre.Create("Contemporary Classical", "Modern classical compositions", classicalGenre.Id, 3),
            
            // Rock sub-genres
            Genre.Create("Blues Rock", "Rock music combined with blues", rockGenre.Id, 1),
            Genre.Create("Jazz Rock", "Rock music with jazz influences", rockGenre.Id, 2),
            
            // Latin sub-genres
            Genre.Create("Bossa Nova", "Brazilian music style with jazz influences", latinGenre.Id, 1),
            Genre.Create("Samba", "Brazilian music and dance style", latinGenre.Id, 2),
            Genre.Create("Salsa", "Popular dance music style", latinGenre.Id, 3)
        };

        _context.Genres.AddRange(subGenres);
        _logger.LogInformation("Seeded {GenreCount} main genres and {SubGenreCount} sub-genres", genres.Length, subGenres.Length);
    }

    private async Task SeedMusicalKeysAsync()
    {
        _logger.LogInformation("Seeding musical keys...");

        if (await _context.MusicalKeys.AnyAsync())
        {
            _logger.LogInformation("Musical keys already exist, skipping seeding.");
            return;
        }

        var musicalKeys = new[]
        {
            // Major keys (sharps)
            MusicalKey.CMajor(),
            MusicalKey.GMajor(),
            MusicalKey.DMajor(),
            MusicalKey.AMajor(),
            MusicalKey.EMajor(),
            MusicalKey.BMajor(),
            MusicalKey.FSharpMajor(),
            MusicalKey.CSharpMajor(),
            
            // Major keys (flats)
            MusicalKey.FMajor(),
            MusicalKey.BbMajor(),
            MusicalKey.EbMajor(),
            MusicalKey.AbMajor(),
            MusicalKey.DbMajor(),
            MusicalKey.GbMajor(),
            
            // Minor keys (sharps)
            MusicalKey.AMinor(),
            MusicalKey.EMinor(),
            MusicalKey.BMinor(),
            MusicalKey.FSharpMinor(),
            MusicalKey.CSharpMinor(),
            MusicalKey.GSharpMinor(),
            MusicalKey.DSharpMinor(),
            MusicalKey.ASharpMinor(),
            
            // Minor keys (flats)
            MusicalKey.DMinor(),
            MusicalKey.GMinor(),
            MusicalKey.CMinor(),
            MusicalKey.FMinor(),
            MusicalKey.BbMinor(),
            MusicalKey.EbMinor(),
            MusicalKey.AbMinor()
        };

        _context.MusicalKeys.AddRange(musicalKeys);
        _logger.LogInformation("Seeded {KeyCount} musical keys", musicalKeys.Length);
    }

    private async Task SeedPeopleAsync()
    {
        _logger.LogInformation("Seeding famous musicians and composers...");

        if (await _context.People.AnyAsync())
        {
            _logger.LogInformation("People already exist, skipping seeding.");
            return;
        }

        var people = new[]
        {
            // Jazz legends
            Person.Create("Duke Ellington", "American composer, pianist, and leader of jazz orchestra", 1899, 1974, "American", "https://en.wikipedia.org/wiki/Duke_Ellington"),
            Person.Create("Miles Davis", "American trumpeter, bandleader, and composer", 1926, 1991, "American", "https://en.wikipedia.org/wiki/Miles_Davis"),
            Person.Create("John Coltrane", "American jazz saxophonist and composer", 1926, 1967, "American", "https://en.wikipedia.org/wiki/John_Coltrane"),
            Person.Create("Charlie Parker", "American jazz saxophonist and composer", 1920, 1955, "American", "https://en.wikipedia.org/wiki/Charlie_Parker"),
            Person.Create("Bill Evans", "American jazz pianist and composer", 1929, 1980, "American", "https://en.wikipedia.org/wiki/Bill_Evans"),
            Person.Create("Thelonious Monk", "American jazz pianist and composer", 1917, 1982, "American", "https://en.wikipedia.org/wiki/Thelonious_Monk"),
            Person.Create("Ella Fitzgerald", "American jazz singer", 1917, 1996, "American", "https://en.wikipedia.org/wiki/Ella_Fitzgerald"),
            Person.Create("Louis Armstrong", "American trumpeter and vocalist", 1901, 1971, "American", "https://en.wikipedia.org/wiki/Louis_Armstrong"),
            
            // Classical composers
            Person.Create("Johann Sebastian Bach", "German composer and musician of Baroque period", 1685, 1750, "German", "https://en.wikipedia.org/wiki/Johann_Sebastian_Bach"),
            Person.Create("Wolfgang Amadeus Mozart", "Austrian composer of Classical period", 1756, 1791, "Austrian", "https://en.wikipedia.org/wiki/Wolfgang_Amadeus_Mozart"),
            Person.Create("Ludwig van Beethoven", "German composer and pianist", 1770, 1827, "German", "https://en.wikipedia.org/wiki/Ludwig_van_Beethoven"),
            Person.Create("Frédéric Chopin", "Polish composer and virtuoso pianist", 1810, 1849, "Polish", "https://en.wikipedia.org/wiki/Frédéric_Chopin"),
            Person.Create("Claude Debussy", "French composer of impressionist music", 1862, 1918, "French", "https://en.wikipedia.org/wiki/Claude_Debussy"),
            
            // Blues and R&B
            Person.Create("B.B. King", "American blues guitarist and singer", 1925, 2015, "American", "https://en.wikipedia.org/wiki/B.B._King"),
            Person.Create("Ray Charles", "American singer, songwriter, pianist, and composer", 1930, 2004, "American", "https://en.wikipedia.org/wiki/Ray_Charles"),
            Person.Create("Stevie Wonder", "American singer, songwriter, and multi-instrumentalist", 1950, null, "American", "https://en.wikipedia.org/wiki/Stevie_Wonder"),
            
            // Bossa Nova and Latin
            Person.Create("Antonio Carlos Jobim", "Brazilian composer, pianist, songwriter, arranger and singer", 1927, 1994, "Brazilian", "https://en.wikipedia.org/wiki/Antônio_Carlos_Jobim"),
            Person.Create("João Gilberto", "Brazilian singer and guitarist", 1931, 2019, "Brazilian", "https://en.wikipedia.org/wiki/João_Gilberto"),
            
            // Popular music
            Person.Create("George Gershwin", "American composer and pianist", 1898, 1937, "American", "https://en.wikipedia.org/wiki/George_Gershwin"),
            Person.Create("Cole Porter", "American composer and songwriter", 1891, 1964, "American", "https://en.wikipedia.org/wiki/Cole_Porter"),
            Person.Create("Irving Berlin", "American composer and lyricist", 1888, 1989, "American", "https://en.wikipedia.org/wiki/Irving_Berlin"),
            Person.Create("Jerome Kern", "American composer of musical theatre and popular music", 1885, 1945, "American", "https://en.wikipedia.org/wiki/Jerome_Kern"),
            Person.Create("Richard Rodgers", "American composer of songs and Broadway musicals", 1902, 1979, "American", "https://en.wikipedia.org/wiki/Richard_Rodgers"),
            
            // Contemporary
            Person.Create("Herbie Hancock", "American pianist, keyboardist, bandleader, and composer", 1940, null, "American", "https://en.wikipedia.org/wiki/Herbie_Hancock"),
            Person.Create("Chick Corea", "American jazz composer, keyboardist, bandleader and percussionist", 1941, 2021, "American", "https://en.wikipedia.org/wiki/Chick_Corea")
        };

        _context.People.AddRange(people);
        _logger.LogInformation("Seeded {PersonCount} famous musicians and composers", people.Length);
    }

    private async Task SeedTagsAsync()
    {
        _logger.LogInformation("Seeding common tags...");

        if (await _context.Tags.AnyAsync())
        {
            _logger.LogInformation("Tags already exist, skipping seeding.");
            return;
        }

        var tags = new[]
        {
            // Skill level tags
            Tag.Beginner(),
            Tag.Intermediate(),
            Tag.Advanced(),
            
            // Style tags
            Tag.Swing(),
            Tag.Ballad(),
            Tag.UpTempo(),
            Tag.Standard(),
            Tag.Popular(),
            
            // Additional common tags
            Tag.Create("vocal", "Songs with vocal parts"),
            Tag.Create("instrumental", "Instrumental arrangements"),
            Tag.Create("lead-sheet", "Simple melody and chord notation"),
            Tag.Create("full-arrangement", "Complete musical arrangement"),
            Tag.Create("chord-chart", "Chord progressions only"),
            Tag.Create("fake-book", "Collection of songs with basic notation"),
            Tag.Create("transcription", "Transcribed from recordings"),
            Tag.Create("original", "Original composition"),
            Tag.Create("cover", "Cover version of existing song"),
            Tag.Create("public-domain", "Public domain composition"),
            Tag.Create("copyrighted", "Copyrighted material"),
            
            // Instrument tags
            Tag.Create("piano", "Piano arrangements"),
            Tag.Create("guitar", "Guitar arrangements"),
            Tag.Create("bass", "Bass parts included"),
            Tag.Create("drums", "Drum arrangements"),
            Tag.Create("horn-section", "Horn section arrangements"),
            Tag.Create("strings", "String section arrangements"),
            Tag.Create("big-band", "Big band arrangements"),
            Tag.Create("small-combo", "Small ensemble arrangements"),
            Tag.Create("solo", "Solo instrument arrangements"),
            
            // Tempo and feel tags
            Tag.Create("fast", "Fast tempo songs"),
            Tag.Create("medium", "Medium tempo songs"),
            Tag.Create("slow", "Slow tempo songs"),
            Tag.Create("waltz", "Waltz time signature"),
            Tag.Create("latin-feel", "Latin rhythm and feel"),
            Tag.Create("shuffle", "Shuffle rhythm"),
            Tag.Create("straight-eighth", "Straight eighth note feel"),
            
            // Educational tags
            Tag.Create("sight-reading", "Good for sight-reading practice"),
            Tag.Create("improvisation", "Good for improvisation practice"),
            Tag.Create("chord-study", "Useful for studying chord progressions"),
            Tag.Create("theory", "Music theory concepts demonstrated"),
            Tag.Create("technique", "Technical skill development"),
            
            // Historical/Cultural tags
            Tag.Create("great-american-songbook", "Part of Great American Songbook"),
            Tag.Create("broadway", "From Broadway musicals"),
            Tag.Create("movie-soundtrack", "From movie soundtracks"),
            Tag.Create("tv-theme", "Television theme songs"),
            Tag.Create("traditional", "Traditional folk songs"),
            Tag.Create("spiritual", "Spiritual or religious songs"),
            Tag.Create("christmas", "Christmas and holiday songs"),
            
            // Quality and origin tags
            Tag.Create("professional", "Professional quality arrangement"),
            Tag.Create("student", "Suitable for students"),
            Tag.Create("educational", "Educational purpose"),
            Tag.Create("performance", "Performance ready"),
            Tag.Create("practice", "For practice purposes"),
            Tag.Create("jam-session", "Good for jam sessions")
        };

        _context.Tags.AddRange(tags);
        _logger.LogInformation("Seeded {TagCount} common tags", tags.Length);
    }
}