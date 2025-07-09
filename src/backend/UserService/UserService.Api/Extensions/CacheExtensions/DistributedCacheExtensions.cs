using System.Text.Json;

using Microsoft.Extensions.Caching.Distributed;

namespace UserService.Api.Extensions.CacheExtensions
{
    public static class DistributedCacheExtensions
    {
        public static async Task SetJsonAsync<T>(this IDistributedCache cache, string key, T value, TimeSpan? expiry = null)
        {
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiry ?? TimeSpan.FromMinutes(5)
            };
            var json = JsonSerializer.Serialize(value);
            await cache.SetStringAsync(key, json, options);
        }

        public static async Task<T?> GetJsonAsync<T>(this IDistributedCache cache, string key)
        {
            var json = await cache.GetStringAsync(key);
            return string.IsNullOrEmpty(json) ? default : JsonSerializer.Deserialize<T>(json);
        }
    }
}
