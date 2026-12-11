using DonationHub.Application.Features.Auth.Register;
using DonationHub.Domain.Enums;

namespace DonationHub.Applications.Tests.Features.Auth;

public class RegisterRequestValidatorTests
{
    private readonly RegisterCommandValidator validator = new();

    //. Creating a moq with test values to be tested 
    private static RegisterRequestDTO Request(string password, string? confirmPassword = null) =>
        new()
        {
            UserName = "donor_1",
            FullName = "Donor One",
            Email = "donor@example.com",
            Password = password,
            ConfirmPassword = confirmPassword ?? password,
            PreferredLanguage = PreferredLanguage.en
        };

    //. the password policy: at least 8 characters with upper, lower and a digit
    [Theory]
    [InlineData("Pass1")]          //. too short
    [InlineData("password1")]      //. no uppercase letter
    [InlineData("PASSWORD1")]      //. no lowercase letter
    [InlineData("Password")]       //. no digit
    [InlineData("")]               //. empty
    public void Validate_WhenThePasswordBreaksThePolicy_ReturnsAPasswordError(string password)
    {
        //. the validator works on the command, so the request is wrapped first
        var result = validator.Validate(new RegisterCommand(Request(password)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName.EndsWith(nameof(RegisterRequestDTO.Password)));
    }
}
