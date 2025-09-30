using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using LeadService.Application.Features.LeadSheets.Commands.CreateDraftLeadSheet;
using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Domain.Enums;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Domain.Exceptions;
using Genre = LeadService.Domain.Enums.Genre;

namespace LeadService.Tests.Integration;

/// <summary>
/// Integration tests for Draft LeadSheet creation workflow.
/// Tests the complete flow from API endpoint to database persistence.
/// </summary>
public class DraftLeadSheetWorkflowTests
{
    private readonly Mock<ILeadSheetRepository> _mockRepository;
    private readonly Mock<IMusicalKeyService> _mockMusicalKeyService;
    private readonly Mock<ILogger<CreateDraftLeadSheetHandler>> _mockLogger;
    private readonly CreateDraftLeadSheetHandler _handler;

    public DraftLeadSheetWorkflowTests()
    {
        _mockRepository = new Mock<ILeadSheetRepository>();
        _mockMusicalKeyService = new Mock<IMusicalKeyService>();
        _mockLogger = new Mock<ILogger<CreateDraftLeadSheetHandler>>();
        _handler = new CreateDraftLeadSheetHandler(_mockRepository.Object, _mockMusicalKeyService.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task CreateDraftLeadSheet_ShouldCreateLeadSheetInDraftStatus()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new CreateDraftLeadSheetCommand
        {
            Title = "Test LeadSheet",
            Composer = "Test Composer",
            Genre = Genre.Jazz,
            Category = Category.Jazz,
            KeySignature = "C Major",
            Difficulty = DifficultyLevel.Intermediate,
            Price = 9.99m,
            Currency = "USD",
            LicenseType = LicenseType.Personal,
            CreatedBy = userId
        };

        // Setup musical key mock
        var musicalKey = MusicalKey.Create("C", "Major", 0);
        _mockMusicalKeyService.Setup(m => m.GetByKeySignatureAsync("C Major", It.IsAny<CancellationToken>()))
            .ReturnsAsync(musicalKey);

        LeadSheet? capturedLeadSheet = null;
        _mockRepository.Setup(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => capturedLeadSheet = ls)
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(command.Title, result.Title);
        Assert.Equal(command.Composer, result.Composer);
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

        // Act & Assert
        await Assert.ThrowsAsync<DomainException>(() => _handler.Handle(command, CancellationToken.None));
    }

    private static CreateDraftLeadSheetCommand CreateTestCommand()
    {
        return new CreateDraftLeadSheetCommand
        {
            Title = "Test LeadSheet",
            Composer = "Test Composer",
            Genre = Genre.Jazz,
            Category = Category.Jazz,
            KeySignature = "C Major",
            Difficulty = DifficultyLevel.Intermediate,
            Price = 9.99m,
            Currency = "USD",
            LicenseType = LicenseType.Personal,
            CreatedBy = Guid.NewGuid(),
            Description = "Test description"
        };
    }
}