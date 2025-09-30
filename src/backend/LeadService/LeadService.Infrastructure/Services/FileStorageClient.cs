using LeadService.Application.DTOs.FileStorage;
using LeadService.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Shared.Infrastructure.Constants;
using Shared.Infrastructure.Services;
using System.Net.Http.Json;
using System.Text.Json;

namespace LeadService.Infrastructure.Services
{
    /// <summary>
    /// HTTP client for communicating with FileStorageService.
    /// Implements resilience patterns, JWT token propagation, and service discovery.
    /// </summary>
    public class FileStorageClient : IFileStorageClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<FileStorageClient> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public FileStorageClient(HttpClient httpClient, ILogger<FileStorageClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            };
        }

        public async Task<GenerateUploadUrlResponseDto> GenerateUploadUrlAsync(
            GenerateUploadUrlRequestDto request, 
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("Generating upload URL for file {FileName} with purpose {Purpose}", 
                    request.FileName, request.Purpose);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/files/upload-url", 
                    request, 
                    _jsonOptions, 
                    cancellationToken);

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<GenerateUploadUrlResponseDto>(_jsonOptions, cancellationToken);
                
                if (result == null)
                    throw new InvalidOperationException("Failed to deserialize upload URL response");

                _logger.LogInformation("Successfully generated upload URL for file {FileId}", result.FileId);
                return result;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error while generating upload URL for {FileName}", request.FileName);
                throw;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Timeout while generating upload URL for {FileName}", request.FileName);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while generating upload URL for {FileName}", request.FileName);
                throw;
            }
        }

        public async Task<FileResponseDto> ConfirmUploadAsync(
            ConfirmUploadRequestDto request, 
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("Confirming upload for file {FileId}", request.FileId);

                var response = await _httpClient.PostAsJsonAsync(
                    "/api/files/confirm-upload", 
                    request, 
                    _jsonOptions, 
                    cancellationToken);

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<FileResponseDto>(_jsonOptions, cancellationToken);
                
                if (result == null)
                    throw new InvalidOperationException("Failed to deserialize confirm upload response");

                _logger.LogInformation("Successfully confirmed upload for file {FileId}", request.FileId);
                return result;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error while confirming upload for file {FileId}", request.FileId);
                throw;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Timeout while confirming upload for file {FileId}", request.FileId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while confirming upload for file {FileId}", request.FileId);
                throw;
            }
        }

        public async Task<SecureUrlResponseDto> GetSecureDownloadUrlAsync(
            Guid fileId, 
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("Getting secure download URL for file {FileId}", fileId);

                var response = await _httpClient.GetAsync($"/api/files/{fileId}/url", cancellationToken);
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<SecureUrlResponseDto>(_jsonOptions, cancellationToken);
                
                if (result == null)
                    throw new InvalidOperationException("Failed to deserialize secure URL response");

                _logger.LogInformation("Successfully generated secure download URL for file {FileId}", fileId);
                return result;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error while getting secure URL for file {FileId}", fileId);
                throw;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Timeout while getting secure URL for file {FileId}", fileId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while getting secure URL for file {FileId}", fileId);
                throw;
            }
        }

        public async Task<bool> DeleteFileAsync(
            Guid fileId, 
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("Deleting file {FileId}", fileId);

                var response = await _httpClient.DeleteAsync($"/api/files/{fileId}", cancellationToken);
                
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully deleted file {FileId}", fileId);
                    return true;
                }

                _logger.LogWarning("Failed to delete file {FileId}: {StatusCode}", fileId, response.StatusCode);
                return false;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error while deleting file {FileId}", fileId);
                return false;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Timeout while deleting file {FileId}", fileId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while deleting file {FileId}", fileId);
                return false;
            }
        }

        public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _httpClient.GetAsync("/health", cancellationToken);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}