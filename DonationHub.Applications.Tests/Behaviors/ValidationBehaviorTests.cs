using DonationHub.Application.Behaviours;
using DonationHub.Application.CustomErrors;
using DonationHub.Domain.Common;
using FluentValidation;

namespace DonationHub.Applications.Tests.Behaviors;

public class ValidationBehaviorTests
{
    private sealed record SampleRequest(string Name);

    private sealed class SampleRequestValidator : AbstractValidator<SampleRequest>
    {
        public SampleRequestValidator()
            => RuleFor(request => request.Name)
                .NotEmpty().WithMessage("Name is required.");
    }

    private static IValidator<SampleRequest>[] FailingValidator()
        => [new SampleRequestValidator()];

    //. 15. the behaviour stops an invalid request before the handler runs
    [Fact]
    public async Task Handle_WhenTheRequestIsInvalid_ReturnsValidationFailedWithoutCallingTheHandler()
    {
        var behavior = new ValdiationBehavior<SampleRequest, Result>(FailingValidator());
        var handlerCalled = false;

        var result = await behavior.Handle(
            new SampleRequest(string.Empty),
            _ =>
            {
                handlerCalled = true;
                return Task.FromResult(Result.Success());
            },
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.False(handlerCalled);

        var error = Assert.IsType<ValidationErrors>(result.Error);
        Assert.Equal("Validation.Failed", error.Code);
        Assert.Equal(ErrorTypes.Validation, error.Type);
        Assert.True(error.Errors.ContainsKey("Name"));
        Assert.Contains("Name is required.", error.Errors["Name"]);
    }
}
