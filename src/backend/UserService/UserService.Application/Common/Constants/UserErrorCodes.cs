namespace UserService.Application.Common.Constants
{
    /// <summary>
    /// Provides constant error codes for programmatic use in user service operations.
    /// These codes can be used for consistent error identification across the system.
    /// </summary>
    public static class UserErrorCodes
    {
        // --- General Error Codes ---
        public const string OPERATION_FAILED = "OPERATION_FAILED";
        public const string VALIDATION_ERROR = "VALIDATION_ERROR";
        public const string UNEXPECTED_ERROR = "UNEXPECTED_ERROR";
        public const string CONCURRENCY_ERROR = "CONCURRENCY_ERROR";
        public const string DATABASE_ERROR = "DATABASE_ERROR";

        // --- User Specific Error Codes ---
        public const string USER_NOT_FOUND = "USER_NOT_FOUND";
        public const string USER_ALREADY_EXISTS = "USER_ALREADY_EXISTS";
        public const string INVALID_CREDENTIALS = "INVALID_CREDENTIALS";
        public const string EMAIL_NOT_CONFIRMED = "EMAIL_NOT_CONFIRMED";
        public const string ACCOUNT_LOCKED_OUT = "ACCOUNT_LOCKED_OUT";
        public const string INVALID_PASSWORD = "INVALID_PASSWORD";
        public const string PASSWORD_MISMATCH = "PASSWORD_MISMATCH";
        public const string INVALID_VERIFICATION_TOKEN = "INVALID_VERIFICATION_TOKEN";
        public const string USER_IS_INACTIVE = "USER_IS_INACTIVE";
        public const string USER_IS_SUSPENDED = "USER_IS_SUSPENDED";
        public const string USER_IS_PENDING_VERIFICATION = "USER_IS_PENDING_VERIFICATION";
        public const string CANNOT_PROMOTE_ANONYMOUS = "CANNOT_PROMOTE_ANONYMOUS";
        public const string CANNOT_DELETE_ADMIN = "CANNOT_DELETE_ADMIN";
        public const string USER_PROFILE_NOT_FOUND = "USER_PROFILE_NOT_FOUND";
        public const string USER_REGISTRATION_FAILED = "USER_REGISTRATION_FAILED";

        // --- Role Specific Error Codes ---
        public const string ROLE_NOT_FOUND = "ROLE_NOT_FOUND";
        public const string ROLE_ALREADY_EXISTS = "ROLE_ALREADY_EXISTS";
        public const string ROLE_ASSIGNMENT_ERROR = "ROLE_ASSIGNMENT_ERROR";
        public const string ROLE_REMOVAL_ERROR = "ROLE_REMOVAL_ERROR";
        public const string SYSTEM_ROLE_MODIFICATION_ERROR = "SYSTEM_ROLE_MODIFICATION_ERROR";
        public const string USER_ALREADY_HAS_ROLE = "USER_ALREADY_HAS_ROLE";
        public const string USER_DOES_NOT_HAVE_ROLE = "USER_DOES_NOT_HAVE_ROLE";

        // --- Permission Specific Error Codes ---
        public const string PERMISSION_NOT_FOUND = "PERMISSION_NOT_FOUND";
        public const string PERMISSION_ALREADY_EXISTS = "PERMISSION_ALREADY_EXISTS";
        public const string PERMISSION_ASSIGNMENT_ERROR = "PERMISSION_ASSIGNMENT_ERROR";
        public const string PERMISSION_REMOVAL_ERROR = "PERMISSION_REMOVAL_ERROR";
        public const string PERMISSION_DENIED = "PERMISSION_DENIED";

        // --- Preference Specific Error Codes ---
        public const string PREFERENCE_NOT_FOUND = "PREFERENCE_NOT_FOUND";
        public const string PREFERENCE_KEY_INVALID = "PREFERENCE_KEY_INVALID";

        // --- Address Specific Error Codes ---
        public const string ADDRESS_NOT_FOUND = "ADDRESS_NOT_FOUND";
        public const string PRIMARY_ADDRESS_REQUIRED = "PRIMARY_ADDRESS_REQUIRED";
        public const string ADDRESS_LIMIT_EXCEEDED = "ADDRESS_LIMIT_EXCEEDED";

        // --- Consent Specific Error Codes ---
        public const string CONSENT_NOT_FOUND = "CONSENT_NOT_FOUND";
        public const string CONSENT_ALREADY_AGREED = "CONSENT_ALREADY_AGREED";
        public const string CONSENT_REQUIRED = "CONSENT_REQUIRED";

        // --- Audit Log Specific Error Codes ---
        public const string AUDIT_LOG_ENTRY_CREATED = "AUDIT_LOG_ENTRY_CREATED"; // While a success, it's also a distinct code.
        public const string AUDIT_LOG_NOT_FOUND = "AUDIT_LOG_NOT_FOUND";
        public const string NO_AUDIT_LOGS_FOUND = "NO_AUDIT_LOGS_FOUND";

        public static string INVALID_OPERATION  = "INVALID_OPERATION";
    }
}
