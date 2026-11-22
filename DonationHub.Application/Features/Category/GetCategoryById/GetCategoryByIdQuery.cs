using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Category.GetCategoryById
{
    public sealed record GetCategoryByIdQuery(Guid Id) : IRequest<ResultValue<CategoryResponseDTO>>;
}
