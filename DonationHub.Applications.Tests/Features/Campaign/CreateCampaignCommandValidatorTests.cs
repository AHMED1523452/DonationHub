using DonationHub.Application.Features.Campaign.CreateCampaign;
using DonationHub.Applications.Tests.TestSupport;

namespace DonationHub.Applications.Tests.Features.Campaign;

public class CreateCampaignCommandValidatorTests
{
    private readonly CreateCampaignCommandValidator validator = new();

    private static CreateCampaignCommand ValidCommand() =>
        new(new CreateCampaignRequestDTO
        {
            TitleAr = "حملة",
            TitleEn = "Campaign",
            GoalAmount = 1000m,
            EndDate = TestData.Clock.GetUtcNow().UtcDateTime.AddDays(45),
            CategoryId = Guid.NewGuid()
        });

    [Fact]
    public void Validate_WithACompletePayload_ReturnsValid()
    {
        Assert.True(validator.Validate(ValidCommand()).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-500)]
    public void Validate_WhenTheGoalIsNotPositive_ReturnsAnErrorForTheGoal(decimal goalAmount)
    {
        var command = ValidCommand();
        command.RequestDTO.GoalAmount = goalAmount;

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "RequestDTO.GoalAmount");
    }
}
