namespace UserService.Domain.Exceptions
{
    public class AssignmentException : DomainException // Generic for role/permission assignments
    {
        public AssignmentException(string message) : base(message)
        {
            ErrorCode = "ASSIGNMENT_ERROR";
        }
    }

    public class RoleAssignmentException : AssignmentException
    {
        public RoleAssignmentException(string message) : base(message)
        {
            ErrorCode = "ROLE_ASSIGNMENT_ERROR";
        }
    }

    public class PermissionAssignmentException : AssignmentException
    {
        public PermissionAssignmentException(string message) : base(message)
        {
            ErrorCode = "PERMISSION_ASSIGNMENT_ERROR";
        }
    }
}
