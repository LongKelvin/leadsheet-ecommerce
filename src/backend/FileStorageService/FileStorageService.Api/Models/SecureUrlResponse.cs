using System;
using System.Text.Json.Serialization;

namespace FileStorageService.Api.Models
{
    public class SecureUrlResponse
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("expiresAt")]
        public DateTime ExpiresAt { get; set; }
    }
}
