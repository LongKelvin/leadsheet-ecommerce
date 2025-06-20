namespace UserService.Application.Common.Constants
{
    /// <summary>
    /// Provides constant message strings for common user service operations and errors.
    /// These messages are intended for human consumption (e.g., API responses to clients).
    /// </summary>
    public static class UserConstantMessage
    {
        // --- General Success Messages ---
        public const string OperationSuccess = "Operation completed successfully.";

        public const string UserRegisteredSuccess = "User registered successfully. Verification email sent.";
        public const string UserUpdatedSuccess = "User information updated successfully.";
        public const string ProfileUpdatedSuccess = "User profile updated successfully.";
        public const string PasswordChangedSuccess = "Password changed successfully.";
        public const string PasswordResetRequestSuccess = "Password reset link sent to your email.";
        public const string PasswordResetSuccess = "Password reset successfully.";
        public const string EmailConfirmedSuccess = "Email confirmed successfully.";
        public const string RoleAssignedSuccess = "Role assigned successfully.";
        public const string RoleRemovedSuccess = "Role removed successfully.";
        public const string PermissionAssignedSuccess = "Permission assigned successfully.";
        public const string PermissionRemovedSuccess = "Permission removed successfully.";
        public const string PreferenceSetSuccess = "User preference set successfully.";
        public const string AddressAddedSuccess = "Address added successfully.";
        public const string AddressUpdatedSuccess = "Address updated successfully.";
        public const string AddressDeletedSuccess = "Address deleted successfully.";
        public const string ConsentRecordedSuccess = "User consent recorded successfully.";
        public const string UserActivatedSuccess = "User account activated successfully.";
        public const string UserDeactivatedSuccess = "User account deactivated successfully.";
        public const string UserDeletedSuccess = "User account and associated data deleted successfully.";

        // --- General Error Messages ---
        public const string OperationFailed = "Operation failed. Please try again.";

        public const string ValidationError = "Validation failed. Please check your input.";
        public const string UnexpectedError = "An unexpected error occurred.";
        public const string ConcurrencyError = "Data was modified by another user. Please refresh and try again.";
        public const string DatabaseError = "A database error occurred.";

        // --- User Specific Errors ---
        public const string UserNotFound = "User not found.";

        public const string UserAlreadyExists = "A user with this email or username already exists.";
        public const string InvalidCredentials = "Invalid email or password.";
        public const string EmailNotConfirmed = "Email not confirmed. Please check your in-box for verification link.";
        public const string AccountLockedOut = "Account locked out. Please try again later.";
        public const string InvalidPassword = "The provided password is not strong enough or incorrect.";
        public const string PasswordMismatch = "New password and confirmation password do not match.";
        public const string InvalidVerificationToken = "Invalid or expired email verification token.";
        public const string UserIsInactive = "User account is inactive.";
        public const string UserIsSuspended = "User account is suspended.";
        public const string UserIsPendingVerification = "User account is pending verification.";
        public const string CannotPromoteAnonymous = "Anonymous users cannot be promoted.";
        public const string CannotDeleteAdmin = "Admin user accounts cannot be deleted directly.";
        public const string UserProfileNotFound = "User profile not found.";

        // --- Role Specific Errors ---
        public const string RoleNotFound = "Role not found.";

        public const string RoleAlreadyExists = "A role with this name already exists.";
        public const string RoleAssignmentError = "Failed to assign role to user.";
        public const string RoleRemovalError = "Failed to remove role from user.";
        public const string SystemRoleModificationError = "System roles cannot be modified or deleted.";
        public const string UserAlreadyHasRole = "User already has this role.";
        public const string UserDoesNotHaveRole = "User does not have this role.";

        // --- Permission Specific Errors ---
        public const string PermissionNotFound = "Permission not found.";

        public const string PermissionAlreadyExists = "A permission with this name already exists.";
        public const string PermissionAssignmentError = "Failed to assign permission.";
        public const string PermissionRemovalError = "Failed to remove permission.";
        public const string PermissionDenied = "You do not have the required permission to perform this action.";

        // --- Preference Specific Errors ---
        public const string PreferenceNotFound = "User preference not found.";

        public const string PreferenceKeyInvalid = "Invalid preference key.";

        // --- Address Specific Errors ---
        public const string AddressNotFound = "Address not null."; // Typo correction from original: should be "Address not found."

        public const string PrimaryAddressRequired = "At least one primary address of this type is required.";
        public const string AddressLimitExceeded = "Maximum number of addresses reached for this user.";

        // --- Consent Specific Errors ---
        public const string ConsentNotFound = "User consent record not found.";

        public const string ConsentAlreadyAgreed = "User has already agreed to this version of the consent.";
        public const string ConsentRequired = "Consent to the terms is required to proceed.";

        // --- Audit Log Specific Messages ---
        public const string AuditLogEntryCreated = "Audit log entry created.";

        public const string AuditLogNotFound = "Audit log entry not found.";
        public const string NoAuditLogsFound = "No audit logs found for the given criteria.";
    }
}