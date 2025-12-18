namespace OrderService.Domain.Exceptions;

/// <summary>
/// Exception thrown when an operation is attempted on an order in an invalid state.
/// Example: Trying to complete an already completed order.
/// </summary>
public sealed class InvalidOrderStateException : Exception
{
    public Guid OrderId { get; }
    public string CurrentState { get; }
    public string AttemptedOperation { get; }

    public InvalidOrderStateException(Guid orderId, string currentState, string attemptedOperation)
        : base($"Cannot perform operation '{attemptedOperation}' on order '{orderId}' in state '{currentState}'.")
    {
        OrderId = orderId;
        CurrentState = currentState;
        AttemptedOperation = attemptedOperation;
    }

    public InvalidOrderStateException(Guid orderId, string currentState, string attemptedOperation, string message)
        : base(message)
    {
        OrderId = orderId;
        CurrentState = currentState;
        AttemptedOperation = attemptedOperation;
    }
}
