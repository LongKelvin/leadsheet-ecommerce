namespace UserService.Domain.Exceptions
{
    public class UserNotFoundException : DomainException
    {
        public UserNotFoundException(Guid userId)
            : base($"User with ID '{userId}' was not found.")
        {
            ErrorCode = "USER_NOT_FOUND";
        }

        public UserNotFoundException(string identifier) // email, username
            : base($"User with identifier '{identifier}' was not found.")
        {
            ErrorCode = "USER_NOT_FOUND";
        }
    }
}
