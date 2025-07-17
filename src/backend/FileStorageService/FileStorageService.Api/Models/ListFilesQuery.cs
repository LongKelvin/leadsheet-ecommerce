using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class ListFilesQuery
    {
        public Guid? OwnerId { get; set; }
        public Guid? LeadSheetId { get; set; }
        public List<string> Tags { get; set; } = new();
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
