namespace OrderService.Domain.Exceptions;

/// <summary>
/// Exception thrown when an order cannot be found by its ID.
/// </summary>
public sealed class OrderNotFoundException : Exception
{
    public Guid OrderId { get; }

    public OrderNotFoundException(Guid orderId)
        : base($"Order with ID '{orderId}' was not found.")
    {
        OrderId = orderId;
    }

    public OrderNotFoundException(Guid orderId, string message)
        : base(message)
    {
        OrderId = orderId;
    }

    public OrderNotFoundException(Guid orderId, string message, Exception innerException)
        : base(message, innerException)
    {
        OrderId = orderId;
    }
}
