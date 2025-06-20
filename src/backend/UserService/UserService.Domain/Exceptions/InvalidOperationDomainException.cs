namespace UserService.Domain.Exceptions
{
    public class InvalidOperationDomainException : DomainException
    {
        public InvalidOperationDomainException(string message) : base(message)
        {
            ErrorCode = "INVALID_DOMAIN_OPERATION";
        }
    }
}
