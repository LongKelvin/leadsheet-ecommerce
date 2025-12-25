using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class UploadFileResponse
    {
        public Guid FileId { get; set; }
        public string Url { get; set; } = string.Empty;
        public string Metadata { get; set; } = string.Empty;
    }
}
