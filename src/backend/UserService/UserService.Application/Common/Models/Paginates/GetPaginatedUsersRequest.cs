using UserService.Domain.Enums;

namespace UserService.Application.Common.Models.Paginates
{
    public class GetPaginatedUsersRequest
    {
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public string? SearchTerm { get; set; }
        public UserType? UserType { get; set; }
        public bool? IsActive { get; set; }
        public string? SortBy { get; set; }
        public bool SortAscending { get; set; } = true;
    }
}
