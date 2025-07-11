// Ignore Spelling: Api

namespace UserService.Api.Extensions.StringExtensions
{
    public static class StringListExtensions
    {
        /// <summary>
        /// Joins a List&lt;string&gt; into a single string using a custom separator.
        /// </summary>
        /// <param name="source">The list of strings.</param>
        /// <param name="separator">The separator to use (default: comma).</param>
        /// <returns>A single string with all list elements joined.</returns>
        public static string ToSingleString(this List<string> source, string separator = ", ")
        {
            if (source == null || source.Count == 0)
                return string.Empty;

            return string.Join(separator, source);
        }

        public static List<string> ToStringList(this string input, char separator = ',')
        {
            if (string.IsNullOrWhiteSpace(input))
                return [];

            return [.. input.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
        }

    }

}
