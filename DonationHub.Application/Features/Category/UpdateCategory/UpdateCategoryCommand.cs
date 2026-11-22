using DonationHub.Application.Features.Category.GetCategoryById;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Category.UpdateCategory
{
    public sealed record UpdateCategoryCommand(Guid Id, UpdateCategoryRequestDTO requestDTO)
        : IRequest<ResultValue<CategoryResponseDTO>>;
}
