using LeadService.Application.DTOs;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;

namespace LeadService.Application.Mappers;

public static class LeadSheetMapper
{
    public static LeadSheetDto ToDto(LeadSheet leadSheet)
    {
        // Extract person data from normalized relationships (no DisplayOrder property available)
        var composers = leadSheet.People?.Where(p => p.Role == PersonRole.Composer)
            .Where(p => p.IsPrimary) // Primary first
            .Select(p => p.Person.Name)
            .Union(leadSheet.People?.Where(p => p.Role == PersonRole.Composer)
                .Where(p => !p.IsPrimary)
                .Select(p => p.Person.Name) ?? Enumerable.Empty<string>())
            .ToList() ?? new List<string>();
        var arrangers = leadSheet.People?.Where(p => p.Role == PersonRole.Arranger)
            .Where(p => p.IsPrimary) // Primary first
            .Select(p => p.Person.Name)
            .Union(leadSheet.People?.Where(p => p.Role == PersonRole.Arranger)
                .Where(p => !p.IsPrimary)
                .Select(p => p.Person.Name) ?? Enumerable.Empty<string>())
            .ToList() ?? new List<string>();
        var lyricists = leadSheet.People?.Where(p => p.Role == PersonRole.Lyricist)
            .Where(p => p.IsPrimary) // Primary first
            .Select(p => p.Person.Name)
            .Union(leadSheet.People?.Where(p => p.Role == PersonRole.Lyricist)
                .Where(p => !p.IsPrimary)
                .Select(p => p.Person.Name) ?? Enumerable.Empty<string>())
            .ToList() ?? new List<string>();

        // Extract primary genre from normalized relationships
        var primaryGenre = leadSheet.Genres?.FirstOrDefault(g => g.IsPrimary)?.Genre?.Name ?? string.Empty;

        // Extract main files from normalized relationships
        var mainFile = leadSheet.Files?.FirstOrDefault(f => f.FileType == FileType.MainPdf);
        var audioPreview = leadSheet.Files?.FirstOrDefault(f => f.FileType == FileType.AudioPreview);
        var thumbnail = leadSheet.Files?.FirstOrDefault(f => f.FileType == FileType.Thumbnail);

        return new LeadSheetDto
        {
            Id = leadSheet.Id,
            Title = leadSheet.Title,
            Composer = string.Join(", ", composers),
            Arranger = string.Join(", ", arrangers),
            Lyricist = string.Join(", ", lyricists),
            Genre = Enum.TryParse<Domain.Enums.Genre>(primaryGenre, out var genreEnum) ? genreEnum : Domain.Enums.Genre.Other,
            KeySignature = leadSheet.MusicalKey?.Name ?? string.Empty,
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
                Url = $"/api/files/{mainFile.FileId}", // URL will be resolved by FileStorageService
                ContentType = mainFile.MimeType ?? "application/pdf",
                FileSize = mainFile.FileSizeBytes ?? 0,
                DisplaySize = FormatFileSize(mainFile.FileSizeBytes ?? 0)
            } : null,
            
            AudioPreview = audioPreview != null ? new FileReferenceDto
            {
                FileId = audioPreview.FileId,
                ObjectKey = audioPreview.ObjectKey,
                Url = $"/api/files/{audioPreview.FileId}",
                ContentType = audioPreview.MimeType ?? "audio/mpeg",
                FileSize = audioPreview.FileSizeBytes ?? 0,
                DisplaySize = FormatFileSize(audioPreview.FileSizeBytes ?? 0)
            } : null,
            
            Thumbnail = thumbnail != null ? new FileReferenceDto
            {
                FileId = thumbnail.FileId,
                ObjectKey = thumbnail.ObjectKey,
                Url = $"/api/files/{thumbnail.FileId}",
                ContentType = thumbnail.MimeType ?? "image/jpeg",
                FileSize = thumbnail.FileSizeBytes ?? 0,
                DisplaySize = FormatFileSize(thumbnail.FileSizeBytes ?? 0)
            } : null,
            
            // File URLs for API compatibility
            MainFileUrl = mainFile?.ObjectKey,
            AudioPreviewUrl = audioPreview?.ObjectKey,
            ThumbnailUrl = thumbnail?.ObjectKey,
            
            // Status tracking
            Status = leadSheet.Status,
            
            Price = leadSheet.CurrentPrice,
            Currency = leadSheet.Pricing?.Currency ?? "USD",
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
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024:F1} KB";
        if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024 * 1024):F1} MB";
        return $"{bytes / (1024 * 1024 * 1024):F1} GB";
    }
}