using System;

namespace FileStorageService.Api.Models
{
    public class SecureUrlResponse
    {
        public string Url { get; set; }
        public DateTime ExpiresAt { get; set; }
    }
}
