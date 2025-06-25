namespace UserService.Domain.Exceptions
{
    public class InvalidUserStateException : DomainException
    {
        public InvalidUserStateException(string message) : base(message)
        {
            ErrorCode = "INVALID_USER_STATE";
        }

        public InvalidUserStateException(Guid userId, string operation, string currentState)
            : base($"Cannot perform operation '{operation}' for user '{userId}' in state '{currentState}'.")
        {
            ErrorCode = "INVALID_USER_STATE";
        }
    }
}
