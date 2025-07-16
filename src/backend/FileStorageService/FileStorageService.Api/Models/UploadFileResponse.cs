using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class UploadFileResponse
    {
        public Guid FileId { get; set; }
        public string Url { get; set; }
        public string Metadata { get; set; }
    }
}
