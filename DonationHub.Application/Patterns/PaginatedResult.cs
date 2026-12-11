
namespace DonationHub.Application.Patterns
{
    public class PaginatedResult<T>
    {
        public string? Message { get; set; }
        public bool IsSuccess { get; set; } = true;
        public IEnumerable<T> Items { get; set; } = new List<T>();
        public PaginationMetadata Pagination { get; set; } = new PaginationMetadata();


        //. Builds the paged envelope and the metadata in one place
        //. to avoid new in each calling 
        public static PaginatedResult<T> Create(IEnumerable<T> items,
                                                int totalCount,
                                                int page,
                                                int pageSize,
                                                string? message = null)
            => new()
            {
                Message = message,
                Items = items,
                Pagination = new PaginationMetadata
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    TotalPages = pageSize > 0
                                 ? (int)System.Math.Ceiling(totalCount / (double)pageSize)
                                 : 0
                },
            };
    }
}
