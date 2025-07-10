namespace UserService.Api.Extensions.StringExtensions
{
    public static class StringExtensions
    {
        public static string CapitalizeFirstLetter(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            return char.ToUpperInvariant(input[0]) + input.Substring(1);
        }
    }
}