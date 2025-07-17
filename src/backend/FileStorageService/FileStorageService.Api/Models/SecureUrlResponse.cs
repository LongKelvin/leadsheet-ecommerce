using System;

namespace FileStorageService.Api.Models
{
    public class SecureUrlResponse
    {
        public string Url { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}
