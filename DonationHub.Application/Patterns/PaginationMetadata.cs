
namespace DonationHub.Application.Patterns
{
    public class PaginationMetadata
    {
        public int Page { get; init; }
        public int PageSize { get; init; }
        public int TotalCount { get; init; }
        public int TotalPages { get; init; }
        public bool HasNextPage  => Page < TotalPages;
        public bool HasPreviousPage => Page > 1;
    }
}