using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class ShareFileRequest
    {
        public Guid FileId { get; set; }
        public List<Guid> UserIds { get; set; }
        public List<string> Permissions { get; set; }
    }
}
