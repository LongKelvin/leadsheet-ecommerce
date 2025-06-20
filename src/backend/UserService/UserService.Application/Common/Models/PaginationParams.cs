namespace UserService.Application.Common.Models
{
    /// <summary>
    /// Represents parameters for pagination
    /// </summary>
    public class PaginationParams
    {
        private const int MaxPageSize = 100;
        private int _pageSize = 10;

        /// <summary>
        /// The current page number
        /// </summary>
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// The number of items per page. Clamped to a maximum value.
        /// </summary>
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = (value > MaxPageSize) ? MaxPageSize : value;
        }

        /// <summary>
        /// Gets the number of items to skip for the current page.
        /// </summary>
        public int Skip => (PageNumber - 1) * PageSize;
    }
}
