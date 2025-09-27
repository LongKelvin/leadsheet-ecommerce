using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using UserService.Application.Interfaces;

namespace UserService.Application.Services
{
    /// <summary>
    /// Service for resolving file IDs to URLs by communicating with FileStorageService.
    /// Provides abstraction layer between UserService and storage implementation.
    /// </summary>
    public interface IFileUrlResolver
    {
        /// <summary>
        /// Resolves a file ID to a secure, temporary URL for client access.
        /// Returns null if file ID is null or file doesn't exist.
        /// </summary>
        /// <param name="fileId">The file ID from FileStorageService</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Secure URL for file access, or null if not found</returns>
        Task<string?> ResolveFileUrlAsync(Guid? fileId, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Resolves an object key (like "users/123/avatar/abc.jpg") to a secure, temporary URL for client access.
        /// Returns null if object key is null or empty, or if file doesn't exist.
        /// </summary>
        /// <param name="objectKey">The object key from FileStorageService</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Secure URL for file access, or null if not found</returns>
        Task<string?> ResolveObjectKeyToUrlAsync(string? objectKey, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Resolves multiple file IDs to URLs in a single call for efficiency.
        /// </summary>
        /// <param name="fileIds">Collection of file IDs to resolve</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Dictionary mapping file ID to resolved URL (missing entries for not found files)</returns>
        Task<Dictionary<Guid, string>> ResolveFileUrlsAsync(IEnumerable<Guid> fileIds, CancellationToken cancellationToken = default);
    }
    
    /// <summary>
    /// Implementation of IFileUrlResolver that calls FileStorageService to get secure URLs.
    /// </summary>
    public class FileUrlResolver : IFileUrlResolver
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<FileUrlResolver> _logger;

        public FileUrlResolver(IHttpClientFactory httpClientFactory, ILogger<FileUrlResolver> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<string?> ResolveFileUrlAsync(Guid? fileId, CancellationToken cancellationToken = default)
        {
            if (!fileId.HasValue)
                return null;

            try
            {
                var fileStorageClient = _httpClientFactory.CreateClient("FileStorageService");
                
                // For profile pictures/avatars, use the public endpoint directly
                // This avoids authentication issues when displaying images in the frontend
                var publicUrl = $"{fileStorageClient.BaseAddress}api/files/public/{fileId}";
                
                // Always try public URL first for avatars - the endpoint will validate if the file
                // is actually an avatar and return 404 if not
                _logger.LogDebug("Returning public URL for file: {FileId}", fileId);
                return publicUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resolving file URL from FileStorageService for FileId: {FileId}", fileId);
                return null;
            }
        }

        public async Task<string?> ResolveObjectKeyToUrlAsync(string? objectKey, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(objectKey))
                return null;

            try
            {
                var fileStorageClient = _httpClientFactory.CreateClient("FileStorageService");
                
                // Call FileStorageService to resolve object key to URL
                var response = await fileStorageClient.GetAsync($"/api/files/by-key/{Uri.EscapeDataString(objectKey)}/url", cancellationToken);
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync(cancellationToken);
                    var fileUrlResponse = System.Text.Json.JsonSerializer.Deserialize<FileUrlResponse>(content);
                    
                    _logger.LogDebug("Successfully resolved object key to URL: {ObjectKey} -> {Url}", objectKey, fileUrlResponse?.Url);
                    return fileUrlResponse?.Url;
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    _logger.LogDebug("File not found for object key: {ObjectKey}", objectKey);
                    return null;
                }
                else
                {
                    _logger.LogError("Failed to resolve object key to URL from FileStorageService. ObjectKey: {ObjectKey}, StatusCode: {StatusCode}", 
                        objectKey, response.StatusCode);
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resolving object key to URL from FileStorageService for ObjectKey: {ObjectKey}", objectKey);
                return null;
            }
        }

        public async Task<Dictionary<Guid, string>> ResolveFileUrlsAsync(IEnumerable<Guid> fileIds, CancellationToken cancellationToken = default)
        {
            var result = new Dictionary<Guid, string>();
            var fileIdList = fileIds.ToList();
            
            if (!fileIdList.Any())
                return result;

            try
            {
                var fileStorageClient = _httpClientFactory.CreateClient("FileStorageService");
                
                // Call FileStorageService batch endpoint to get multiple URLs
                var requestContent = JsonContent.Create(fileIdList);
                var response = await fileStorageClient.PostAsync("/api/files/urls", requestContent, cancellationToken);
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync(cancellationToken);
                    var batchResponse = System.Text.Json.JsonSerializer.Deserialize<Dictionary<Guid, string>>(content);
                    return batchResponse ?? new Dictionary<Guid, string>();
                }
                else
                {
                    _logger.LogError("Failed to resolve batch file URLs from FileStorageService. StatusCode: {StatusCode}", response.StatusCode);
                    
                    // Fallback to individual calls
                    foreach (var fileId in fileIdList)
                    {
                        var url = await ResolveFileUrlAsync(fileId, cancellationToken);
                        if (url != null)
                            result[fileId] = url;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resolving batch file URLs from FileStorageService");
                
                // Fallback to individual calls
                foreach (var fileId in fileIdList)
                {
                    var url = await ResolveFileUrlAsync(fileId, cancellationToken);
                    if (url != null)
                        result[fileId] = url;
                }
            }

            return result;
        }
    }
    
    /// <summary>
    /// Response model for FileStorageService file URL endpoint.
    /// </summary>
    public class FileUrlResponse
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("expiresAt")]
        public DateTime ExpiresAt { get; set; }
    }
}
