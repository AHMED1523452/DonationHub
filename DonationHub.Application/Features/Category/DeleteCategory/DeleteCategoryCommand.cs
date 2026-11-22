using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Category.DeleteCategory
{
    public sealed record DeleteCategoryCommand(Guid Id) : IRequest<ResultValue<string>>;
}
