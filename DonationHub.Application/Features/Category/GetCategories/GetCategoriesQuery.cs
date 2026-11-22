using DonationHub.Application.Features.Category.GetCategoryById;
using DonationHub.Application.Patterns;
using MediatR;

namespace DonationHub.Application.Features.Category.GetCategories
{
    public sealed record GetCategoriesQuery(int Page = 1, int PageSize = 10, string? SearchTerm = null)
        : IRequest<PaginatedResult<CategoryResponseDTO>>;
}
