using Microsoft.AspNetCore.Identity;

namespace UserService.Application.Extensions
{
    /// <summary>
    /// Provides extension methods for string collections.
    /// </summary>
    public static class StringExtensions
    {
        /// <summary>
        /// Concatenates all elements of a string collection into a single string,
        /// separated by a specified delimiter. If the collection is null or empty,
        /// an empty string is returned.
        /// </summary>
        /// <param name="source">The enumerable collection of strings.</param>
        /// <param name="separator">The string to use as a separator. Defaults to ", ".</param>
        /// <returns>A single string containing all elements, or an empty string if the source is null or empty.</returns>
        public static string ToSingleString(this IEnumerable<string> source, string separator = ", ")
        {
            // Check if the source collection is null or empty to prevent NullReferenceException
            // and return an empty string as a default.
            if (source == null || !source.Any())
            {
                return string.Empty;
            }

            // Use string.Join to concatenate the strings with the specified separator.
            return string.Join(separator, source);
        }

        /// <summary>
        /// Concatenates the descriptions of all IdentityError instances in a collection
        /// into a single string, separated by a specified delimiter.
        /// If the collection is null or empty, an empty string is returned.
        /// </summary>
        /// <param name="source">The enumerable collection of IdentityError instances.</param>
        /// <param name="separator">The string to use as a separator. Defaults to ", ".</param>
        /// <returns>A single string containing all error descriptions, or an empty string if the source is null or empty.</returns>
        public static string ToSingleString(this IEnumerable<IdentityError> source, string separator = ", ")
        {
            // Check if the source collection is null or empty.
            if (source == null || !source.Any())
            {
                return string.Empty;
            }

            // Select the Description property from each IdentityError and then join them.
            return string.Join(separator, source.Select(e => e.Description));
        }
    }
}