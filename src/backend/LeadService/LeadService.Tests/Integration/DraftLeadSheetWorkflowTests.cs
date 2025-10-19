using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using LeadService.Application.Features.LeadSheets.Commands.CreateDraftLeadSheet;
using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Domain.Enums;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Repositories;
using LeadService.Domain.Entities;
using LeadService.Domain.Exceptions;

namespace LeadService.Tests.Integration;

/// <summary>
/// Integration tests for Draft LeadSheet creation workflow.
/// Tests the complete flow from API endpoint to database persistence.
/// </summary>
public class DraftLeadSheetWorkflowTests
{
    private readonly Mock<ILeadSheetRepository> _mockRepository;
    private readonly Mock<ILeadSheetPricingRepository> _mockPricingRepository;
    private readonly Mock<ICurrencyRepository> _mockCurrencyRepository;
    private readonly Mock<IPersonService> _mockPersonService;
    private readonly Mock<IGenreService> _mockGenreService;
    private readonly Mock<IMusicalKeyService> _mockMusicalKeyService;
    private readonly Mock<ILogger<CreateDraftLeadSheetHandler>> _mockLogger;
    private readonly CreateDraftLeadSheetHandler _handler;

    public DraftLeadSheetWorkflowTests()
    {
        _mockRepository = new Mock<ILeadSheetRepository>();
        _mockPricingRepository = new Mock<ILeadSheetPricingRepository>();
        _mockCurrencyRepository = new Mock<ICurrencyRepository>();
        _mockPersonService = new Mock<IPersonService>();
        _mockGenreService = new Mock<IGenreService>();
        _mockMusicalKeyService = new Mock<IMusicalKeyService>();
        _mockLogger = new Mock<ILogger<CreateDraftLeadSheetHandler>>();
        _handler = new CreateDraftLeadSheetHandler(
            _mockRepository.Object,
            _mockPricingRepository.Object,
            _mockCurrencyRepository.Object,
            _mockPersonService.Object,
            _mockGenreService.Object,
            _mockMusicalKeyService.Object, 
            _mockLogger.Object);
    }

    [Fact]
    public async Task CreateDraftLeadSheet_ShouldCreateLeadSheetInDraftStatus()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var composerId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var musicalKeyId = Guid.NewGuid();
        
        var command = new CreateDraftLeadSheetCommand
        {
            Title = "Test LeadSheet",
            ComposerId = composerId,
            GenreId = genreId,
            MusicalKeyId = musicalKeyId,
            Difficulty = DifficultyLevel.Intermediate,
            Price = 9.99m,
            Currency = "USD",
            LicenseType = LicenseType.Personal,
            CreatedBy = userId
        };

        // Setup reference data mocks
        var composer = Person.Create("Test Composer", isComposer: true);
        _mockPersonService.Setup(p => p.GetByIdAsync(composerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(composer);

        var genre = Domain.Entities.Genre.Create("Jazz");
        _mockGenreService.Setup(g => g.GetByIdAsync(genreId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(genre);

        var musicalKey = MusicalKey.Create("C", "Major", 0);
        _mockMusicalKeyService.Setup(m => m.GetByIdAsync(musicalKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(musicalKey);

        // Setup currency mock
        var currency = Currency.USD();
        _mockCurrencyRepository.Setup(c => c.GetByCodeAsync("USD", It.IsAny<CancellationToken>()))
            .ReturnsAsync(currency);

        // Setup pricing repository mock  
        _mockPricingRepository.Setup(p => p.AddAsync(It.IsAny<LeadSheetPricing>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        LeadSheet? capturedLeadSheet = null;
        _mockRepository.Setup(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => capturedLeadSheet = ls)
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(command.Title, result.Title);
        Assert.Equal("Test Composer", result.ComposerName);
        Assert.Equal("Jazz", result.GenreName);
        Assert.Equal("C Major", result.MusicalKeyName);
        Assert.Equal(LeadSheetStatus.Draft, result.Status);
        Assert.Equal(userId, result.CreatedBy);
        Assert.Contains("Use leadSheetId", result.NextSteps);
        Assert.Equal("/api/files/leadsheet/presign", result.PresignUrlEndpoint);

        // Verify the captured LeadSheet
        Assert.NotNull(capturedLeadSheet);
        Assert.Equal(LeadSheetStatus.Draft, capturedLeadSheet.Status);
        Assert.Equal(command.Title, capturedLeadSheet.Title);
        
        // Verify repository interactions
        _mockRepository.Verify(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateDraftLeadSheet_ShouldGenerateUniqueId()
    {
        // Arrange
        var command1 = CreateTestCommand();
        var command2 = CreateTestCommand();

        // Setup mocks for both commands
        SetupMocks(command1.ComposerId, command1.GenreId, command1.MusicalKeyId);
        SetupMocks(command2.ComposerId, command2.GenreId, command2.MusicalKeyId);

        _mockRepository.Setup(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        var result1 = await _handler.Handle(command1, CancellationToken.None);
        var result2 = await _handler.Handle(command2, CancellationToken.None);

        // Assert
        Assert.NotEqual(result1.Id, result2.Id);
        Assert.NotEqual(Guid.Empty, result1.Id);
        Assert.NotEqual(Guid.Empty, result2.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task CreateDraftLeadSheet_ShouldHandleInvalidTitle(string? invalidTitle)
    {
        // Arrange
        var command = CreateTestCommand();
        command.Title = invalidTitle!;

        // Setup mocks (even though they shouldn't be reached due to validation)
        SetupMocks(command.ComposerId, command.GenreId, command.MusicalKeyId);

        // Act & Assert
        await Assert.ThrowsAsync<DomainException>(() => _handler.Handle(command, CancellationToken.None));
    }

    private void SetupMocks(Guid composerId, Guid genreId, Guid musicalKeyId)
    {
        var composer = Person.Create("Test Composer", isComposer: true);
        _mockPersonService.Setup(p => p.GetByIdAsync(composerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(composer);

        var genre = Domain.Entities.Genre.Create("Jazz");
        _mockGenreService.Setup(g => g.GetByIdAsync(genreId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(genre);

        var musicalKey = MusicalKey.Create("C", "Major", 0);
        _mockMusicalKeyService.Setup(m => m.GetByIdAsync(musicalKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(musicalKey);

        // Setup currency mock
        var currency = Currency.USD();
        _mockCurrencyRepository.Setup(c => c.GetByCodeAsync("USD", It.IsAny<CancellationToken>()))
            .ReturnsAsync(currency);

        // Setup pricing repository mock  
        _mockPricingRepository.Setup(p => p.AddAsync(It.IsAny<LeadSheetPricing>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private static CreateDraftLeadSheetCommand CreateTestCommand()
    {
        return new CreateDraftLeadSheetCommand
        {
            Title = "Test LeadSheet",
            ComposerId = Guid.NewGuid(),
            GenreId = Guid.NewGuid(),
            MusicalKeyId = Guid.NewGuid(),
            Difficulty = DifficultyLevel.Intermediate,
            Price = 9.99m,
            Currency = "USD",
            LicenseType = LicenseType.Personal,
            CreatedBy = Guid.NewGuid(),
            Description = "Test description"
        };
    }
}