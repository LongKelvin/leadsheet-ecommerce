using LeadService.Application.DTOs;
using LeadService.Application.Common;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;

namespace LeadService.Application.Mappers;

public static class LeadSheetMapper
{
    private static string? _storagePublicEndpoint;
    private static string? _storageBucketName;

    /// <summary>
    /// Configure storage settings for URL generation (call during app startup)
    /// </summary>
    public static void ConfigureStorage(string publicEndpoint, string bucketName)
    {
        _storagePublicEndpoint = publicEndpoint?.TrimEnd('/');
        _storageBucketName = bucketName;
    }

    /// <summary>
    /// Generate full URL from object key using configured storage provider
    /// </summary>
    private static string? GenerateFileUrl(string? objectKey)
    {
        if (string.IsNullOrWhiteSpace(objectKey) || 
            string.IsNullOrWhiteSpace(_storagePublicEndpoint) || 
            string.IsNullOrWhiteSpace(_storageBucketName))
        {
            return null;
        }

        return $"{_storagePublicEndpoint}/{_storageBucketName}/{objectKey}";
    }

    public static LeadSheetDto ToDto(LeadSheet leadSheet)
    {
        // Extract person data from normalized relationships
        var primaryComposer = leadSheet.People?.FirstOrDefault(p => p.Role == PersonRole.Composer && p.IsPrimary);
        var primaryArranger = leadSheet.People?.FirstOrDefault(p => p.Role == PersonRole.Arranger && p.IsPrimary);
        var primaryLyricist = leadSheet.People?.FirstOrDefault(p => p.Role == PersonRole.Lyricist && p.IsPrimary);

        // Extract primary genre from normalized relationships
        var primaryGenre = leadSheet.Genres?.FirstOrDefault(g => g.IsPrimary);

        // Extract main files from normalized relationships
        var mainFile = leadSheet.Files?.FirstOrDefault(f => f.FileType == FileType.MainPdf);
        var audioPreview = leadSheet.Files?.FirstOrDefault(f => f.FileType == FileType.AudioPreview);
        var thumbnail = leadSheet.Files?.FirstOrDefault(f => f.FileType == FileType.Thumbnail);

        return new LeadSheetDto
        {
            Id = leadSheet.Id,
            Title = leadSheet.Title,

            // Reference data with IDs and names
            ComposerId = primaryComposer?.PersonId,
            ComposerName = primaryComposer?.Person?.Name,
            ArrangerId = primaryArranger?.PersonId,
            ArrangerName = primaryArranger?.Person?.Name,
            LyricistId = primaryLyricist?.PersonId,
            LyricistName = primaryLyricist?.Person?.Name,
            GenreId = primaryGenre?.GenreId,
            GenreName = primaryGenre?.Genre?.Name,
            MusicalKeyId = leadSheet.MusicalKeyId,
            MusicalKeyName = leadSheet.MusicalKey?.Name,
            Tempo = leadSheet.Tempo,
            TimeSignature = leadSheet.TimeSignature,
            Difficulty = leadSheet.Difficulty,
            DurationSeconds = leadSheet.DurationSeconds,
            Description = leadSheet.Description,
            ChordProgression = leadSheet.ChordProgression,
            Form = leadSheet.Form,

            MainFile = mainFile != null ? new FileReferenceDto
            {
                FileId = mainFile.FileId,
                ObjectKey = mainFile.ObjectKey,
                Url = GenerateFileUrl(mainFile.ObjectKey), // Generate URL from ObjectKey + storage config
                ContentType = mainFile.MimeType ?? "application/pdf",
                FileSize = mainFile.FileSizeBytes ?? 0,
                DisplaySize = FormatFileSize(mainFile.FileSizeBytes ?? 0)
            } : null,

            AudioPreview = audioPreview != null ? new FileReferenceDto
            {
                FileId = audioPreview.FileId,
                ObjectKey = audioPreview.ObjectKey,
                Url = GenerateFileUrl(audioPreview.ObjectKey), // Generate URL from ObjectKey + storage config
                ContentType = audioPreview.MimeType ?? "audio/mpeg",
                FileSize = audioPreview.FileSizeBytes ?? 0,
                DisplaySize = FormatFileSize(audioPreview.FileSizeBytes ?? 0)
            } : null,

            Thumbnail = thumbnail != null ? new FileReferenceDto
            {
                FileId = thumbnail.FileId,
                ObjectKey = thumbnail.ObjectKey,
                Url = GenerateFileUrl(thumbnail.ObjectKey), // Generate URL from ObjectKey + storage config
                ContentType = thumbnail.MimeType ?? "image/jpeg",
                FileSize = thumbnail.FileSizeBytes ?? 0,
                DisplaySize = FormatFileSize(thumbnail.FileSizeBytes ?? 0)
            } : null,

            // Generate preview URLs dynamically from stored object keys
            PdfPreviewUrls = leadSheet.PreviewObjectKeys?.ToDictionary(
                kvp => kvp.Key,
                kvp => GenerateFileUrl(kvp.Value)
            ).Where(kvp => kvp.Value != null)
             .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!),

            // File URLs generated dynamically from ObjectKeys and storage provider config
            MainFileUrl = GenerateFileUrl(leadSheet.MainFileObjectKey),
            AudioPreviewUrl = GenerateFileUrl(leadSheet.AudioPreviewObjectKey),
            ThumbnailUrl = GenerateFileUrl(leadSheet.ThumbnailObjectKey),

            // Status tracking
            Status = leadSheet.Status,

            Price = leadSheet.CurrentPrice,
            Currency = leadSheet.Pricing?.Currency?.Code ?? "USD",
            CurrencyInfo = leadSheet.Pricing?.Currency != null ? CurrencyMapper.ToDto(leadSheet.Pricing.Currency) : null,
            IsPublished = leadSheet.IsPublished,
            IsFree = leadSheet.IsFree,
            LicenseType = leadSheet.LicenseType,

            CreatedBy = leadSheet.CreatedBy,
            CreatedAt = leadSheet.CreatedAt,
            UpdatedAt = leadSheet.UpdatedAt,
            Version = leadSheet.Version,

            DownloadCount = leadSheet.Statistics?.DownloadCount ?? 0,
            ViewCount = leadSheet.Statistics?.ViewCount ?? 0,
            AverageRating = leadSheet.Statistics?.AverageRating ?? 0,
            RatingCount = leadSheet.Statistics?.RatingCount ?? 0
        };
    }

    private static string FormatFileSize(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";
        if (bytes < 1024 * 1024)
            return $"{bytes / 1024:F1} KB";
        if (bytes < 1024 * 1024 * 1024)
            return $"{bytes / (1024 * 1024):F1} MB";
        return $"{bytes / (1024 * 1024 * 1024):F1} GB";
    }
}