using Microsoft.Extensions.Logging;
using Moq;
using LeadService.Application.Features.LeadSheets.Commands.CreateDraftLeadSheet;
using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;
using LeadService.Application.Constants;
using LeadService.Application.Interfaces;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
using Genre = LeadService.Domain.Enums.Genre;

namespace LeadService.Tests.Integration;

/// <summary>
/// End-to-end integration tests for the complete microservices workflow.
/// Tests the full flow: Draft creation → File upload event → Status transition.
/// </summary>
public class EndToEndWorkflowTests
{
    private readonly Mock<ILeadSheetRepository> _mockRepository;
    private readonly Mock<IMusicalKeyService> _mockMusicalKeyService;
    private readonly Mock<ILogger<CreateDraftLeadSheetHandler>> _mockDraftLogger;
    private readonly Mock<ILogger<FileUploadedIntegrationEventHandler>> _mockEventLogger;
    private readonly CreateDraftLeadSheetHandler _draftHandler;
    private readonly FileUploadedIntegrationEventHandler _eventHandler;

    public EndToEndWorkflowTests()
    {
        _mockRepository = new Mock<ILeadSheetRepository>();
        _mockMusicalKeyService = new Mock<IMusicalKeyService>();
        _mockDraftLogger = new Mock<ILogger<CreateDraftLeadSheetHandler>>();
        _mockEventLogger = new Mock<ILogger<FileUploadedIntegrationEventHandler>>();

        _draftHandler = new CreateDraftLeadSheetHandler(_mockRepository.Object, _mockMusicalKeyService.Object, _mockDraftLogger.Object);
        _eventHandler = new FileUploadedIntegrationEventHandler(_mockRepository.Object, _mockEventLogger.Object);
    }    [Fact]
    public async Task CompleteWorkflow_DraftCreationThenMainFileUpload_ShouldTransitionToReady()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var leadSheetId = Guid.NewGuid();
        var fileId = Guid.NewGuid();

        // Setup musical key mock
        var musicalKey = MusicalKey.Create("C", "Major", 0);
        _mockMusicalKeyService.Setup(m => m.GetByKeySignatureAsync("C Major", It.IsAny<CancellationToken>()))
            .ReturnsAsync(musicalKey);

        // Step 1: Create Draft LeadSheet
        var draftCommand = new CreateDraftLeadSheetCommand
        {
            Title = "Complete Workflow Test",
            Composer = "Test Composer",
            Genre = Genre.Jazz,
            Category = Category.Jazz,
            KeySignature = "C Major",
            Difficulty = DifficultyLevel.Intermediate,
            Price = 12.99m,
            CreatedBy = userId
        };

        LeadSheet? createdLeadSheet = null;
        _mockRepository.Setup(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => 
            {
                createdLeadSheet = ls;
                // Simulate setting the ID as would happen in repository
                var idProperty = typeof(LeadSheet).GetProperty("Id");
                idProperty?.SetValue(ls, leadSheetId);
            })
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Step 2: Setup for event handling
        _mockRepository.Setup(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdLeadSheet);

        LeadSheet? finalLeadSheet = null;
        _mockRepository.Setup(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => finalLeadSheet = ls)
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        // Step 1: Create Draft LeadSheet
        var draftResult = await _draftHandler.Handle(draftCommand, CancellationToken.None);
        
        // Step 2: Simulate file upload event (main file)
        var uploadEvent = new FileUploadedIntegrationEvent
        {
            EventType = "FileUploadedEvent",
            EntityType = FileConstants.EntityTypes.LeadSheet,
            EntityId = leadSheetId,
            FileId = fileId,
            OwnerId = userId,
            Purpose = FileConstants.LeadSheetFilePurposes.Main,
            ObjectKey = $"leadsheets/{leadSheetId}/main/{fileId}.pdf",
            FileName = "complete-workflow-test.pdf",
            ContentType = "application/pdf",
            FileSize = 2048000,
            StorageProvider = "MinIO",
            UploadedAt = DateTime.UtcNow
        };
        
        await _eventHandler.HandleAsync(uploadEvent, CancellationToken.None);

        // Assert
        // Verify Draft Creation
        Assert.NotNull(draftResult);
        Assert.Equal(LeadSheetStatus.Draft, draftResult.Status);
        Assert.Equal(draftCommand.Title, draftResult.Title);
        Assert.Equal(userId, draftResult.CreatedBy);
        Assert.Contains("/api/files/leadsheet/presign", draftResult.PresignUrlEndpoint);

        // Verify Status Transition to Ready
        Assert.NotNull(finalLeadSheet);
        Assert.Equal(LeadSheetStatus.Ready, finalLeadSheet.Status);
        
        // Verify Repository Interactions
        _mockRepository.Verify(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockRepository.Verify(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()), Times.Once);
        _mockRepository.Verify(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteWorkflow_DraftThenAudioThenMain_ShouldOnlyTransitionOnMainFile()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var leadSheetId = Guid.NewGuid();
        var audioFileId = Guid.NewGuid();
        var mainFileId = Guid.NewGuid();

        var draftCommand = CreateTestDraftCommand(userId);

        LeadSheet? createdLeadSheet = null;
        _mockRepository.Setup(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => 
            {
                createdLeadSheet = ls;
                var idProperty = typeof(LeadSheet).GetProperty("Id");
                idProperty?.SetValue(ls, leadSheetId);
            })
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        _mockRepository.Setup(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdLeadSheet);

        var statusChanges = new List<LeadSheetStatus>();
        _mockRepository.Setup(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => statusChanges.Add(ls.Status))
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        // Step 1: Create Draft
        await _draftHandler.Handle(draftCommand, CancellationToken.None);
        
        // Step 2: Upload audio file (should not change status)
        var audioEvent = CreateFileUploadEvent(leadSheetId, audioFileId, userId, FileConstants.LeadSheetFilePurposes.AudioPreview);
        await _eventHandler.HandleAsync(audioEvent, CancellationToken.None);
        
        // Step 3: Upload main file (should transition to Ready)
        var mainEvent = CreateFileUploadEvent(leadSheetId, mainFileId, userId, FileConstants.LeadSheetFilePurposes.Main);
        await _eventHandler.HandleAsync(mainEvent, CancellationToken.None);

        // Assert
        Assert.Equal(2, statusChanges.Count);
        Assert.Equal(LeadSheetStatus.Draft, statusChanges[0]); // After audio upload
        Assert.Equal(LeadSheetStatus.Ready, statusChanges[1]); // After main file upload
    }

    [Theory]
    [InlineData(FileConstants.LeadSheetFilePurposes.Main)]
    [InlineData(FileConstants.LeadSheetFilePurposes.AudioPreview)]
    [InlineData(FileConstants.LeadSheetFilePurposes.Thumbnail)]
    public async Task CompleteWorkflow_DifferentFilePurposes_ShouldHandleCorrectly(string purpose)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var leadSheetId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        
        var draftCommand = CreateTestDraftCommand(userId);
        
        LeadSheet? createdLeadSheet = null;
        _mockRepository.Setup(x => x.AddAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => 
            {
                createdLeadSheet = ls;
                var idProperty = typeof(LeadSheet).GetProperty("Id");
                idProperty?.SetValue(ls, leadSheetId);
            })
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        _mockRepository.Setup(x => x.GetByIdAsync(leadSheetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdLeadSheet);

        LeadSheet? finalLeadSheet = null;
        _mockRepository.Setup(x => x.UpdateAsync(It.IsAny<LeadSheet>(), It.IsAny<CancellationToken>()))
            .Callback<LeadSheet, CancellationToken>((ls, ct) => finalLeadSheet = ls)
            .ReturnsAsync((LeadSheet ls, CancellationToken ct) => ls);

        // Act
        await _draftHandler.Handle(draftCommand, CancellationToken.None);
        var uploadEvent = CreateFileUploadEvent(leadSheetId, fileId, userId, purpose);
        await _eventHandler.HandleAsync(uploadEvent, CancellationToken.None);

        // Assert
        Assert.NotNull(finalLeadSheet);
        if (purpose == FileConstants.LeadSheetFilePurposes.Main)
        {
            Assert.Equal(LeadSheetStatus.Ready, finalLeadSheet.Status);
        }
        else
        {
            Assert.Equal(LeadSheetStatus.Draft, finalLeadSheet.Status);
        }
    }

    private static CreateDraftLeadSheetCommand CreateTestDraftCommand(Guid userId)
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
            CreatedBy = userId,
            Description = "Test description"
        };
    }

    private static FileUploadedIntegrationEvent CreateFileUploadEvent(Guid entityId, Guid fileId, Guid ownerId, string purpose)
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
            FileName = $"test-{purpose}-file.pdf",
            ContentType = purpose == FileConstants.LeadSheetFilePurposes.AudioPreview ? "audio/mpeg" : "application/pdf",
            FileSize = 1024000,
            StorageProvider = "MinIO",
            UploadedAt = DateTime.UtcNow
        };
    }
}