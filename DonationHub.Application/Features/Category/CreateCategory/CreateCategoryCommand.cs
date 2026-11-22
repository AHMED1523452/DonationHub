using DonationHub.Application.Features.Category.GetCategoryById;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Category.CreateCategory
{
    public sealed record CreateCategoryCommand(CreateCategoryRequestDTO requestDTO)
        : IRequest<ResultValue<CategoryResponseDTO>>;
}
