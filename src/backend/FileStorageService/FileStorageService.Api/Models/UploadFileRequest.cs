using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class UploadFileRequest
    {
        public IFormFile File { get; set; } = default!;
        public string Purpose { get; set; }  = string.Empty; // avatar, audio, main, watermarked, etc.        
        public string EntityType { get; set; } = string.Empty;
        public Guid EntityId { get; set; }
        public Guid? UserId { get; set; }
        public List<string> UserRoles { get; set; } = [];
        public List<string> Tags { get; set; } = [];
        public string Metadata { get; set; } = string.Empty;
    }

    public enum FilePurpose
    {
        Avatar,
        Main,
        Watermarked,
        Audio,
        Temp,
        Delivery,
        Image,
        Description,
        Processing,
        Misc
    }
}
