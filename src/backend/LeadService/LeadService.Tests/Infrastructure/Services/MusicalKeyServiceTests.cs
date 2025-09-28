using LeadService.Domain.Entities;
using LeadService.Infrastructure.Persistence;
using LeadService.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LeadService.Tests.Infrastructure.Services;

/// <summary>
/// Tests for enhanced musical key discovery functionality
/// </summary>
public class MusicalKeyServiceTests : IDisposable
{
    private readonly LeadServiceDbContext _context;
    private readonly MusicalKeyService _service;
    private readonly Mock<ILogger<MusicalKeyService>> _mockLogger;

    public MusicalKeyServiceTests()
    {
        var options = new DbContextOptionsBuilder<LeadServiceDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new LeadServiceDbContext(options);
        _mockLogger = new Mock<ILogger<MusicalKeyService>>();
        _service = new MusicalKeyService(_context, _mockLogger.Object);

        // Seed some test data
        SeedTestData();
    }

    private void SeedTestData()
    {
        var keys = new[]
        {
            MusicalKey.CMajor(),
            MusicalKey.GMajor(),
            MusicalKey.DMajor(),
            MusicalKey.AMajor(),
            MusicalKey.AMinor(),
            MusicalKey.EMinor(),
            MusicalKey.BMinor(),
            MusicalKey.FSharpMajor(),
            MusicalKey.FSharpMinor()
        };

        _context.MusicalKeys.AddRange(keys);
        _context.SaveChanges();
    }

    [Fact]
    public async Task GetByKeySignatureAsync_ExactMatch_ReturnsCorrectKey()
    {
        // Act
        var result = await _service.GetByKeySignatureAsync("C Major");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("C Major", result.Name);
        Assert.Equal("C", result.KeyLetter);
        Assert.Equal("Major", result.Mode);
    }

    [Fact]
    public async Task GetByKeySignatureAsync_CaseInsensitiveMatch_ReturnsCorrectKey()
    {
        // Act
        var result = await _service.GetByKeySignatureAsync("c major");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("C Major", result.Name);
    }

    [Theory]
    [InlineData("c", "C Major")]
    [InlineData("g", "G Major")]
    [InlineData("d", "D Major")]
    [InlineData("a", "A Major")]
    [InlineData("am", "A Minor")]
    [InlineData("em", "E Minor")]
    [InlineData("bm", "B Minor")]
    public async Task GetByKeySignatureAsync_ShorthandNotation_ReturnsCorrectKey(string input, string expectedName)
    {
        // Act
        var result = await _service.GetByKeySignatureAsync(input);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedName, result.Name);
    }

    [Theory]
    [InlineData("cmajor", "C Major")]
    [InlineData("gmajor", "G Major")]
    [InlineData("aminor", "A Minor")]
    [InlineData("eminor", "E Minor")]
    public async Task GetByKeySignatureAsync_ConcatenatedNotation_ReturnsCorrectKey(string input, string expectedName)
    {
        // Act
        var result = await _service.GetByKeySignatureAsync(input);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedName, result.Name);
    }

    [Theory]
    [InlineData("f#", "F# Major")]
    [InlineData("f#m", "F# Minor")]
    [InlineData("f#major", "F# Major")]
    [InlineData("f#minor", "F# Minor")]
    public async Task GetByKeySignatureAsync_SharpKeys_ReturnsCorrectKey(string input, string expectedName)
    {
        // Act
        var result = await _service.GetByKeySignatureAsync(input);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedName, result.Name);
    }

    [Fact]
    public async Task GetByKeySignatureAsync_EmptyInput_ReturnsNull()
    {
        // Act
        var result = await _service.GetByKeySignatureAsync("");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByKeySignatureAsync_UnknownKey_ReturnsNull()
    {
        // Act
        var result = await _service.GetByKeySignatureAsync("xyz");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByKeySignatureAsync_WhitespaceHandling_ReturnsCorrectKey()
    {
        // Act
        var result = await _service.GetByKeySignatureAsync("  C Major  ");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("C Major", result.Name);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}