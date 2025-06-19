namespace UserService.Application.Helpers
{
    public static class ValidationHelpers
    {
        public static bool IsValidPassword(string password)
        {
            return password.Length >= 8 &&
                   password.Any(char.IsUpper) &&
                   password.Any(char.IsLower) &&
                   password.Any(char.IsDigit) &&
                   password.Any(c => !char.IsLetterOrDigit(c));
        }

        public static bool IsValidEmail(string email)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        public static string MaskEmail(string email)
        {
            var parts = email.Split('@');
            if (parts.Length != 2)
                return "hidden";

            var user = parts[0];
            var domain = parts[1];
            var visible = user.Length > 2 ? user[..2] : user;
            return $"{visible}***@{domain}";
        }
    }
}
