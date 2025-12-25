using Microsoft.EntityFrameworkCore;

namespace UserService.Application.Common.Models
{
    /// <summary>
    /// Represents a list of items that are paginated, including pagination meta-data.
    /// </summary>
    /// <typeparam name="T">The type of the items in the list.</typeparam>
    public class PaginatedList<T> : List<T>
    {
        public int PageNumber { get; private set; }
        public int TotalPages { get; private set; }
        public int TotalCount { get; private set; }
        public int PageSize { get; private set; }

        public PaginatedList(List<T> items, int count, int pageNumber, int pageSize)
        {
            PageNumber = pageNumber;
            TotalPages = (int)Math.Ceiling(count / (double)pageSize);
            TotalCount = count;
            PageSize = pageSize;
            AddRange(items);
        }

        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;

        /// <summary>
        /// Creates a paginated list from an IQueryable source.
        /// </summary>
        public static async Task<PaginatedList<T>> CreateAsync(IQueryable<T> source, PaginationParams pagination)
        {
            var count = await source.CountAsync();
            var items = await source.Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync();

            return new PaginatedList<T>(items, count, pagination.PageNumber, pagination.PageSize);
        }
    }
}
