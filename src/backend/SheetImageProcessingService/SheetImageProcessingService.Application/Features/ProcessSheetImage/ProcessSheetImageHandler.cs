using MediatR;

using Microsoft.Extensions.Logging;

using SheetImageProcessingService.Application.Interfaces;
using SheetImageProcessingService.Domain.Events;
using SheetImageProcessingService.Domain.ValueObjects;

namespace SheetImageProcessingService.Application.Features.ProcessSheetImage;

/// <summary>
/// Handles the processing of lead sheet PDFs to generate preview images.
/// </summary>
public sealed class ProcessSheetImageHandler : IRequestHandler<ProcessSheetImageCommand, ProcessSheetImageResult>
{
    private readonly IPdfProcessorService _pdfProcessor;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<ProcessSheetImageHandler> _logger;

    public ProcessSheetImageHandler(
        IPdfProcessorService pdfProcessor,
        IEventPublisher eventPublisher,
        ILogger<ProcessSheetImageHandler> logger)
    {
        _pdfProcessor = pdfProcessor ?? throw new ArgumentNullException(nameof(pdfProcessor));
        _eventPublisher = eventPublisher ?? throw new ArgumentNullException(nameof(eventPublisher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ProcessSheetImageResult> Handle(ProcessSheetImageCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Processing lead sheet {LeadSheetId} from {ObjectKey} (attempt {RetryAttempt})",
            request.LeadSheetId, request.OriginalObjectKey, request.RetryAttempt);

        try
        {
            // Process the PDF and generate preview images
            var result = await _pdfProcessor.ProcessPdfAsync(
                new ObjectKey(request.OriginalObjectKey),
                request.LeadSheetId,
                cancellationToken);

            if (!result.IsSuccess)
            {
                _logger.LogError(
                    "Failed to process lead sheet {LeadSheetId}: {ErrorMessage}",
                    request.LeadSheetId, result.ErrorMessage);

                // Publish failure event
                await PublishProcessingFailedEventAsync(request, result.ErrorMessage!, exceptionType: "PublishProcessingFailedEvent", cancellationToken);

                return result;
            }

            _logger.LogInformation(
                "Successfully processed lead sheet {LeadSheetId}. Generated {PageCount} preview pages",
                request.LeadSheetId, result.TotalPages);

            // Publish success event
            await PublishPreviewGeneratedEventAsync(request.LeadSheetId, result, cancellationToken);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Unexpected error processing lead sheet {LeadSheetId}",
                request.LeadSheetId);

            // Publish failure event
            await PublishProcessingFailedEventAsync(request, ex.Message, ex.GetType().Name, cancellationToken);

            return ProcessSheetImageResult.Failure($"Unexpected error: {ex.Message}");
        }
    }

    private async Task PublishPreviewGeneratedEventAsync(
        Guid leadSheetId,
        ProcessSheetImageResult result,
        CancellationToken cancellationToken)
    {
        var domainEvent = new LeadSheetPreviewGeneratedEvent
        {
            LeadSheetId = leadSheetId,
            ThumbnailKey = result.ThumbnailKey!,
            Preview1Key = result.Preview1Key!,
            Preview2Key = result.Preview2Key,
            Preview3Key = result.Preview3Key,
            TotalPages = result.TotalPages,
            GeneratedAt = DateTime.UtcNow
        };

        await _eventPublisher.PublishAsync(domainEvent, cancellationToken);

        _logger.LogInformation(
            "Published LeadSheetPreviewGeneratedEvent for lead sheet {LeadSheetId}",
            leadSheetId);
    }

    private async Task PublishProcessingFailedEventAsync(
        ProcessSheetImageCommand request,
        string errorMessage,
        string? exceptionType = null,
        CancellationToken cancellationToken = default)
    {
        var failureEvent = new LeadSheetProcessingFailedEvent
        {
            LeadSheetId = request.LeadSheetId,
            OriginalObjectKey = request.OriginalObjectKey,
            ErrorMessage = errorMessage,
            ExceptionType = exceptionType,
            RetryAttempt = request.RetryAttempt,
            FailedAt = DateTime.UtcNow
        };

        await _eventPublisher.PublishAsync(failureEvent, cancellationToken);

        _logger.LogWarning(
            "Published LeadSheetProcessingFailedEvent for lead sheet {LeadSheetId} (attempt {RetryAttempt})",
            request.LeadSheetId, request.RetryAttempt);
    }
}
