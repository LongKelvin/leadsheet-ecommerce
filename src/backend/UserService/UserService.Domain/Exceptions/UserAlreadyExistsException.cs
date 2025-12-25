namespace UserService.Domain.Exceptions
{
    public class UserAlreadyExistsException : DomainException
    {
        public UserAlreadyExistsException(string identifier, string value)
            : base($"User with {identifier} '{value}' already exists.")
        {
            ErrorCode = "USER_ALREADY_EXISTS";
        }
    }
}
