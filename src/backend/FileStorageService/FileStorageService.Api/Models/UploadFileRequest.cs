using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class UploadFileRequest
    {
        public IFormFile File { get; set; } = default!;
        public Guid? LeadSheetId { get; set; }
        public List<string> Tags { get; set; } = [];
        public string Metadata { get; set; } = string.Empty;
    }
}
