using FileStorageService.Application.DTOs;
using FileStorageService.Application.DTOs.Mappers;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using MediatR;
using Microsoft.Extensions.Configuration;

/// <summary>
/// Handles file download: validates permissions, retrieves meta-data, generates secure URL, publishes event.
/// </summary>
namespace FileStorageService.Application.Features.Files.Download
{
    public class DownloadFileHandler(
        IFileStorageService fileStorageService,
        IMetadataRepository metadataRepository,
        IEventPublisher eventPublisher,
        IUserServiceClient userServiceClient,
        IConfiguration configuration) : IRequestHandler<DownloadFileQuery, FileResponseDto>
    {
        private readonly IFileStorageService _fileStorageService = fileStorageService;
        private readonly IMetadataRepository _metadataRepository = metadataRepository;
        private readonly IEventPublisher _eventPublisher = eventPublisher;
        private readonly IUserServiceClient _userServiceClient = userServiceClient;
        private readonly IConfiguration _configuration = configuration;

        public async Task<FileResponseDto> Handle(DownloadFileQuery request, CancellationToken cancellationToken)
        {
            var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId.ToString(), request.AuthToken);

            if (!isAuthorized)
                throw new AccessDeniedException();

            // Retrieve meta-data
            var metadataEntity = await _metadataRepository.GetByIdAsync(request.FileId, cancellationToken) ?? throw new FileStorageService.Domain.Exceptions.FileNotFoundException();

            // Generate gateway-routed URL instead of direct MinIO URL
            var gatewayBaseUrl = _configuration["ServiceUrls:ApiGateway"] ?? "http://localhost:5041";
            var gatewayUrl = $"{gatewayBaseUrl}/api/files/{request.FileId}";

            await _eventPublisher.PublishAsync(new FileAccessedEvent(request.FileId, request.UserId, DateTime.UtcNow), cancellationToken);

            var metadata = FileMapper.ToModel(metadataEntity);
            var response = FileMapper.ToFileResponseDto(metadata, gatewayUrl);
            return response;
        }
    }
}