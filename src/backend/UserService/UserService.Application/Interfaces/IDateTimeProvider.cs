namespace UserService.Application.Interfaces
{
    /// <summary>
    /// Provides the current date and time in a testable manner.
    /// This abstracts away direct dependency on DateTime.UtcNow.
    /// </summary>
    public interface IDateTimeProvider
    {
        /// <summary>
        /// Gets the current UTC date and time.
        /// </summary>
        DateTime UtcNow { get; }
        DateTimeOffset? OffsetUtcNow { get; }
    }
}
