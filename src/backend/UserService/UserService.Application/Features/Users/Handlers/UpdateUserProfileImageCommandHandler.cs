using System.Text.Json;

using MediatR;

using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Domain.Interfaces;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Users.Handlers
{
    /// <summary>
    /// Handler for updating user profile image via FileStorageService.
    /// </summary>
    public class UpdateUserProfileImageCommandHandler : IRequestHandler<UpdateUserProfileImageCommand, Result<string>>
    {
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<UpdateUserProfileImageCommandHandler> _logger;

        public UpdateUserProfileImageCommandHandler(
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IHttpClientFactory httpClientFactory,
            ILogger<UpdateUserProfileImageCommandHandler> logger)
        {
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<Result<string>> Handle(UpdateUserProfileImageCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // 1. Validate user exists
                var user = await _userRepository.GetUserByIdAsync(request.UserId, u => u.Profile!);
                if (user == null)
                {
                    _logger.LogWarning("User not found for profile image update: {UserId}", request.UserId);
                    return Result<string>.Failure("User not found.", "USER_NOT_FOUND");
                }

                // 2. Validate image file
                if (request.ImageFile == null || request.ImageFile.Length == 0)
                {
                    return Result<string>.Failure("Image file is required.", "INVALID_FILE");
                }

                // Validate file type and size
                var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
                if (!allowedTypes.Contains(request.ImageFile.ContentType.ToLowerInvariant()))
                {
                    return Result<string>.Failure("Invalid file type. Only JPEG, PNG, GIF, and WebP are allowed.", "INVALID_FILE_TYPE");
                }

                const long maxFileSize = 5 * 1024 * 1024; // 5MB
                if (request.ImageFile.Length > maxFileSize)
                {
                    return Result<string>.Failure("File size exceeds 5MB limit.", "FILE_TOO_LARGE");
                }

                // 3. Upload to FileStorageService
                var fileStorageClient = _httpClientFactory.CreateClient("FileStorageService");

                using var content = new MultipartFormDataContent();
                using var fileContent = new StreamContent(request.ImageFile.OpenReadStream());
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(request.ImageFile.ContentType);

                content.Add(fileContent, "file", request.ImageFile.FileName);
                content.Add(new StringContent("avatar"), "purpose");
                content.Add(new StringContent("user"), "entityType");
                content.Add(new StringContent(request.UserId.ToString()), "entityId");
                content.Add(new StringContent(request.UserId.ToString()), "userId");
                content.Add(new StringContent("[]"), "tags");
                content.Add(new StringContent("{}"), "metadata");

                // Add authorization header
                if (!string.IsNullOrEmpty(request.AuthToken))
                {
                    fileStorageClient.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", request.AuthToken);
                }

                var uploadResponse = await fileStorageClient.PostAsync("/api/files/upload", content, cancellationToken);

                if (!uploadResponse.IsSuccessStatusCode)
                {
                    var errorContent = await uploadResponse.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogError("FileStorageService upload failed: {StatusCode} - {Error}",
                        uploadResponse.StatusCode, errorContent);
                    return Result<string>.Failure("Failed to upload image to storage service.", "UPLOAD_FAILED");
                }

                var responseContent = await uploadResponse.Content.ReadAsStringAsync(cancellationToken);
                var uploadResult = JsonSerializer.Deserialize<FileUploadResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (uploadResult == null)
                {
                    return Result<string>.Failure("Invalid response from storage service.", "INVALID_RESPONSE");
                }

                // 4. Store the ObjectKey temporarily - will be updated when event is received
                var tempProfileImageUrl = $"temp:{uploadResult.ObjectKey}";

                // Ensure user has a profile
                if (user.Profile == null)
                {
                    user.Profile = new Domain.Entities.UserProfile
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    await _unitOfWork.UserProfiles.AddAsync(user.Profile);
                }

                // Store temporary reference
#pragma warning disable CS0618 // Type or member is obsolete
                var previousImageUrl = user.Profile.ProfilePictureUrl;
                user.Profile.ProfilePictureUrl = tempProfileImageUrl;
#pragma warning restore CS0618 // Type or member is obsolete
                user.Profile.UpdatedAt = DateTime.UtcNow;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Profile image upload initiated for user {UserId}. FileId: {FileId}",
                    request.UserId, uploadResult.FileId);

                return Result<string>.Success(uploadResult.ObjectKey, "Profile image upload successful. Processing...");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile image for user {UserId}", request.UserId);
                return Result<string>.Failure("An error occurred while updating the profile image.", "UPLOAD_ERROR");
            }
        }
    }

    /// <summary>
    /// Response model for FileStorageService upload
    /// </summary>
    public class FileUploadResponse
    {
        public Guid FileId { get; set; }
        public string ObjectKey { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? Purpose { get; set; }
        public bool IsPublic { get; set; }
    }
}
