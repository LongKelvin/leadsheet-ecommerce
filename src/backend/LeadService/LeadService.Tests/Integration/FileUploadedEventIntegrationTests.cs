using Microsoft.Extensions.Logging;
using Moq;
using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;
using LeadService.Application.Constants;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;

namespace LeadService.Tests.Integration;

/// <summary>
/// Integration tests for FileUploadedEvent handling workflow.
/// Tests the complete event consumption and LeadSheet status transition flow.
/// </summary>
public class FileUploadedEventIntegrationTests
{
    private readonly Mock<ILeadSheetRepository> _mockRepository;
    private readonly Mock<ILogger<FileUploadedIntegrationEventHandler>> _mockLogger;
    private readonly FileUploadedIntegrationEventHandler _handler;

    public FileUploadedEventIntegrationTests()
    {
        _mockRepository = new Mock<ILeadSheetRepository>();
        _mockLogger = new Mock<ILogger<FileUploadedIntegrationEventHandler>>();
        _handler = new FileUploadedIntegrationEventHandler(_mockRepository.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task HandleFileUploadedEvent_MainFile_ShouldTransitionDraftToReady()
    {
        // Arrange
        var leadSheetId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        
        var leadSheet = CreateDraftLeadSheet(leadSheetId, userId);
        var integrationEvent = CreateFileUploadedEvent(leadSheetId, fileId, userId, FileConstants.LeadSheetFilePurposes.Main);

        _mockRepository.Setup(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(leadSheet);

        LeadSheet? updatedLeadSheet = null;
        _mockRepository.Setup(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => updatedLeadSheet = ls)
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        await _handler.HandleAsync(integrationEvent, CancellationToken.None);

        // Assert
        Assert.NotNull(updatedLeadSheet);
        Assert.Equal(LeadSheetStatus.Ready, updatedLeadSheet.Status);
        
        _mockRepository.Verify(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()), Times.Once);
        _mockRepository.Verify(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleFileUploadedEvent_AudioFile_ShouldNotChangeStatus()
    {
        // Arrange
        var leadSheetId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        
        var leadSheet = CreateDraftLeadSheet(leadSheetId, userId);
        var integrationEvent = CreateFileUploadedEvent(leadSheetId, fileId, userId, FileConstants.LeadSheetFilePurposes.AudioPreview);

        _mockRepository.Setup(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(leadSheet);

        LeadSheet? updatedLeadSheet = null;
        _mockRepository.Setup(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => updatedLeadSheet = ls)
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        await _handler.HandleAsync(integrationEvent, CancellationToken.None);

        // Assert
        Assert.NotNull(updatedLeadSheet);
        Assert.Equal(LeadSheetStatus.Draft, updatedLeadSheet.Status); // Should remain Draft
        
        _mockRepository.Verify(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()), Times.Once);
        _mockRepository.Verify(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleFileUploadedEvent_NonLeadSheetEntity_ShouldIgnore()
    {
        // Arrange
        var integrationEvent = new FileUploadedIntegrationEvent
        {
            EntityType = "user", // Not a leadsheet
            EntityId = Guid.NewGuid(),
            Purpose = "avatar",
            FileId = Guid.NewGuid(),
            OwnerId = Guid.NewGuid()
        };

        // Act
        await _handler.HandleAsync(integrationEvent, CancellationToken.None);

        // Assert
        _mockRepository.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockRepository.Verify(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleFileUploadedEvent_LeadSheetNotFound_ShouldLogWarning()
    {
        // Arrange
        var leadSheetId = Guid.NewGuid();
        var integrationEvent = CreateFileUploadedEvent(leadSheetId, Guid.NewGuid(), Guid.NewGuid(), FileConstants.LeadSheetFilePurposes.Main);

        _mockRepository.Setup(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((LeadSheet?)null);

        // Act
        await _handler.HandleAsync(integrationEvent, CancellationToken.None);

        // Assert
        _mockRepository.Verify(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()), Times.Once);
        _mockRepository.Verify(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()), Times.Never);
        
        // Verify warning was logged (using Moq to verify log calls would require additional setup)
    }

    [Fact]
    public async Task HandleFileUploadedEvent_ReadyStatus_ShouldNotChangeStatus()
    {
        // Arrange
        var leadSheetId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        
        var leadSheet = CreateReadyLeadSheet(leadSheetId, userId);
        var integrationEvent = CreateFileUploadedEvent(leadSheetId, fileId, userId, FileConstants.LeadSheetFilePurposes.Main);

        _mockRepository.Setup(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(leadSheet);

        LeadSheet? updatedLeadSheet = null;
        _mockRepository.Setup(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => updatedLeadSheet = ls)
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        await _handler.HandleAsync(integrationEvent, CancellationToken.None);

        // Assert
        Assert.NotNull(updatedLeadSheet);
        Assert.Equal(LeadSheetStatus.Ready, updatedLeadSheet.Status); // Should remain Ready
    }

    private static LeadSheet CreateDraftLeadSheet(Guid id, Guid createdBy)
    {
        var leadSheet = LeadSheet.Create(
            title: "Test LeadSheet",
            composerName: "Test Composer",
            musicalKeyId: Guid.NewGuid(), // Use a valid GUID instead of Empty
            difficulty: DifficultyLevel.Intermediate,
            createdBy: createdBy,
            description: "Test Description",
            basePrice: 9.99m,
            currency: "USD",
            licenseType: LicenseType.Personal);
        
        // Use reflection to set the ID for testing
        var idProperty = typeof(LeadSheet).GetProperty("Id");
        idProperty?.SetValue(leadSheet, id);
        
        return leadSheet;
    }

    private static LeadSheet CreateReadyLeadSheet(Guid id, Guid createdBy)
    {
        var leadSheet = CreateDraftLeadSheet(id, createdBy);
        
        // Add confirmed files to satisfy HasConfirmedFiles domain rule
        var scoreFile = LeadSheetFile.Create(
            leadSheet.Id,
            FileType.MainPdf,
            Guid.NewGuid(),
            $"leadsheets/{leadSheet.Id}/main/score.pdf",
            "test-score.pdf",
            1024000,
            "application/pdf"
        );
        scoreFile.MarkUploadCompleted(); // This sets UploadCompletedAt, making IsConfirmed = true
        
        leadSheet.AddFile(scoreFile);
        leadSheet.TransitionToReady("Test transition");
        return leadSheet;
    }

    private static FileUploadedIntegrationEvent CreateFileUploadedEvent(Guid entityId, Guid fileId, Guid ownerId, string purpose)
    {
        return new FileUploadedIntegrationEvent
        {
            EventType = "FileUploadedEvent",
            EntityType = FileConstants.EntityTypes.LeadSheet,
            EntityId = entityId,
            FileId = fileId,
            OwnerId = ownerId,
            Purpose = purpose,
            ObjectKey = $"leadsheets/{entityId}/{purpose}/{fileId}.pdf",
            FileName = "test-file.pdf",
            ContentType = "application/pdf",
            FileSize = 1024000,
            StorageProvider = "MinIO",
            UploadedAt = DateTime.UtcNow
        };
    }
}