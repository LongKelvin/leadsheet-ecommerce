using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class ShareFileRequest
    {
        public Guid FileId { get; set; }
        public List<Guid> UserIds { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }
}
