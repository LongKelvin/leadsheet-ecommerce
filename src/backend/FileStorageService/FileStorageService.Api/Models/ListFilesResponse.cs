using System;
using System.Collections.Generic;

namespace FileStorageService.Api.Models
{
    public class ListFilesResponse
    {
        public List<FileItemDto> Files { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class FileItemDto
    {
        public Guid FileId { get; set; }
        public string FileName { get; set; }
        public string Url { get; set; }
        public string Metadata { get; set; }
    }
}
