namespace UserService.Application.Interfaces
{
    /// <summary>
    /// Defines the contract for publishing integration messages/events to a message broker.
    /// </summary>
    public interface IMessagePublisher
    {
        /// <summary>
        /// Publishes a message asynchronously to a configured topic/queue.
        /// </summary>
        /// <typeparam name="TMessage">The type of the message to publish.</typeparam>
        /// <param name="message">The message instance.</param>
        Task PublishAsync<TMessage>(TMessage message) where TMessage : class;
    }
}
