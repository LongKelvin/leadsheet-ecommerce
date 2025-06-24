// Ignore Spelling: Utc

using UserService.Application.Interfaces;

namespace UserService.Infrastructure.Services
{
    public sealed class SystemDateTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow => DateTime.UtcNow;

        public DateTimeOffset? OffsetUtcNow => DateTimeOffset.UtcNow;
    }

}
