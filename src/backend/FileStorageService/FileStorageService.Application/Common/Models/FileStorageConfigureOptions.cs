// Ignore Spelling: Mq

namespace FileStorageService.Application.Common.Models
{
    public class StorageOptions
    {
        public string Endpoint { get; set; } = default!;
        public string AccessKey { get; set; } = default!;
        public string SecretKey { get; set; } = default!;
        public string Bucket { get; set; } = default!;
    }

    public class DatabaseOptions
    {
        public string ConnectionString { get; set; } = default!;
    }

    public class RedisOptions
    {
        public string ConnectionString { get; set; } = default!;
    }

}
