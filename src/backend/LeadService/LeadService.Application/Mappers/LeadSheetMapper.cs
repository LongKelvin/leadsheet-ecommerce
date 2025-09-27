using LeadService.Application.DTOs;
using LeadService.Domain.Entities;

namespace LeadService.Application.Mappers;

public static class LeadSheetMapper
{
    public static LeadSheetDto ToDto(LeadSheet leadSheet)
    {
        return new LeadSheetDto
        {
            Id = leadSheet.Id,
            Title = leadSheet.Title,
            Composer = leadSheet.Composer,
            Arranger = leadSheet.Arranger,
            Lyricist = leadSheet.Lyricist,
            Genre = leadSheet.Genre,
            KeySignature = leadSheet.KeySignature.Value,
            Tempo = leadSheet.Tempo,
            TimeSignature = leadSheet.TimeSignature,
            Difficulty = leadSheet.Difficulty,
            DurationSeconds = leadSheet.DurationSeconds,
            Description = leadSheet.Description,
            ChordProgression = leadSheet.ChordProgression,
            Form = leadSheet.Form,
            
            MainFile = leadSheet.MainFile != null ? new FileReferenceDto
            {
                FileId = leadSheet.MainFile.FileId,
                ObjectKey = leadSheet.MainFile.ObjectKey,
                Url = leadSheet.MainFile.Url,
                ContentType = leadSheet.MainFile.ContentType,
                FileSize = leadSheet.MainFile.FileSize,
                DisplaySize = leadSheet.MainFile.GetDisplaySize()
            } : null,
            
            AudioPreview = leadSheet.AudioPreview != null ? new FileReferenceDto
            {
                FileId = leadSheet.AudioPreview.FileId,
                ObjectKey = leadSheet.AudioPreview.ObjectKey,
                Url = leadSheet.AudioPreview.Url,
                ContentType = leadSheet.AudioPreview.ContentType,
                FileSize = leadSheet.AudioPreview.FileSize,
                DisplaySize = leadSheet.AudioPreview.GetDisplaySize()
            } : null,
            
            Thumbnail = leadSheet.Thumbnail != null ? new FileReferenceDto
            {
                FileId = leadSheet.Thumbnail.FileId,
                ObjectKey = leadSheet.Thumbnail.ObjectKey,
                Url = leadSheet.Thumbnail.Url,
                ContentType = leadSheet.Thumbnail.ContentType,
                FileSize = leadSheet.Thumbnail.FileSize,
                DisplaySize = leadSheet.Thumbnail.GetDisplaySize()
            } : null,
            
            Price = leadSheet.Pricing.CurrentPrice,
            Currency = leadSheet.Pricing.Currency,
            IsPublished = leadSheet.IsPublished,
            IsFree = leadSheet.IsFree,
            LicenseType = leadSheet.LicenseType,
            
            CreatedBy = leadSheet.CreatedBy,
            CreatedAt = leadSheet.CreatedAt,
            UpdatedAt = leadSheet.UpdatedAt,
            Version = leadSheet.Version,
            
            DownloadCount = leadSheet.DownloadCount,
            ViewCount = leadSheet.ViewCount,
            AverageRating = leadSheet.AverageRating,
            RatingCount = leadSheet.RatingCount
        };
    }
}