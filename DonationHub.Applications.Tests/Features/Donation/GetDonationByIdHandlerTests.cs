using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Applications.Tests.TestSupport;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Applications.Tests.Features.Donation;

public class GetDonationByIdHandlerTests
{
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FakeCurrentUserService currentUser = new();

    private GetDonationByIdHandler Handler() => new(unitOfWork, currentUser);

    private DonationEntity SeedDonation(Guid donorId)
    {
        var donation = TestData.NewDonation(Guid.NewGuid(), donorId: donorId);
        unitOfWork.Repository<DonationEntity>().Seed(donation);

        return donation;
    }

    //. the donor reads the donation they created
    [Fact]
    public async Task Handle_WithTheDonorOfTheDonation_ReturnsTheDonation()
    {
        var donation = SeedDonation(currentUser.UserId);

        var result = await Handler().Handle(new GetDonationByIdQuery(donation.Id), CancellationToken.None);

        Assert.True(result.isSuccess);
        Assert.Equal(donation.Id, result.Value.Id);
        Assert.Equal(donation.CampaignId, result.Value.CampaignId);
        Assert.Equal(donation.Amount.Amount, result.Value.Amount);
    }

    //. another donor must not learn that the donation exists
    [Fact]
    public async Task Handle_WithAnotherUser_ReturnsDonationNotFound()
    {
        var donation = SeedDonation(Guid.NewGuid());

        var result = await Handler().Handle(new GetDonationByIdQuery(donation.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Donation.NotFound", result.Error.Code);
    }
}
