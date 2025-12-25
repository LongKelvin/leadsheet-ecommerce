using FileStorageService.Application.Common.Constants;
using FluentValidation;

namespace FileStorageService.Application.Features.Files.GenerateUploadUrl;

/// <summary>
/// Validator for GenerateUploadUrlCommand.
/// Validates file properties before generating pre-signed upload URLs.
/// </summary>
public class GenerateUploadUrlValidator : AbstractValidator<GenerateUploadUrlCommand>
{
    public GenerateUploadUrlValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty()
            .WithMessage("File name is required.")
            .MaximumLength(255)
            .WithMessage("File name cannot exceed 255 characters.")
            .Must(BeValidFileName)
            .WithMessage("File name contains invalid characters.");

        RuleFor(x => x.ContentType)
            .NotEmpty()
            .WithMessage("Content type is required.")
            .Must(BeAllowedType)
            .WithMessage("Invalid file type.");

        RuleFor(x => x.Purpose)
            .NotEmpty()
            .WithMessage("File purpose is required.");

        RuleFor(x => x.EntityType)
            .NotEmpty()
            .WithMessage("Entity type is required.")
            .Must(BeValidEntityType)
            .WithMessage("Invalid entity type.");

        RuleFor(x => x.EntityId)
            .NotEmpty()
            .WithMessage("Entity ID is required.");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.FileSize)
            .LessThanOrEqualTo(FileConstants.MaxFileSize)
            .When(x => x.FileSize.HasValue)
            .WithMessage("File size exceeded maximum allowed size.");
    }

    private static bool BeAllowedType(string contentType)
    {
        return FileConstants.AllowedContentTypes.Contains(contentType);
    }

    private static bool BeValidFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        // Check for invalid characters
        var invalidChars = Path.GetInvalidFileNameChars();
        return !fileName.Any(c => invalidChars.Contains(c));
    }

    private static bool BeValidEntityType(string entityType)
    {
        var validEntityTypes = new[] { "user", "leadsheet", "product", "order" };
        return validEntityTypes.Contains(entityType.ToLowerInvariant());
    }
}