namespace UserService.Domain.Exceptions
{
    public class ConsentViolationException : DomainException
    {
        public ConsentViolationException(Guid userId, string consentType)
            : base($"Action violates consent type '{consentType}' for user '{userId}'.")
        {
            ErrorCode = "CONSENT_VIOLATION";
        }
    }
}
