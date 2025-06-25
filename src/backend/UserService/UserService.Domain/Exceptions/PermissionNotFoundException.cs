namespace UserService.Domain.Exceptions
{
    public class PermissionNotFoundException : DomainException
    {
        public PermissionNotFoundException(Guid permissionId)
            : base($"Permission with ID '{permissionId}' was not found.")
        {
            ErrorCode = "PERMISSION_NOT_FOUND";
        }

        public PermissionNotFoundException(string permissionName)
            : base($"Permission with name '{permissionName}' was not found.")
        {
            ErrorCode = "PERMISSION_NOT_FOUND";
        }
    }
}
