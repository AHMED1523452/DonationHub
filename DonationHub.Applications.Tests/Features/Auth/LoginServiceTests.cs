using DonationHub.Application.Features.Auth.Login;
using DonationHub.Applications.Tests.TestSupport;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace DonationHub.Applications.Tests.Features.Auth;

//. an unknown email and a wrong password must be indistinguishable to the caller
public class LoginServiceTests
{
    private const string KnownEmail = "known@example.com";
    private const string KnownPassword = "Passw0rd!";

    private static LoginService BuildService()
    {
        var store = new Mock<IUserStore<ApplicationUser>>(); //. Don't forget the IUserService is a built in interface to be used to bring the columns

        var userManager = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = KnownEmail,
            UserName = "known",
            FullName = "Known User",
            EmailConfirmed = true
        };

        userManager.Setup(manager => manager.FindByEmailAsync(KnownEmail))
                   .ReturnsAsync(user);

        userManager.Setup(manager => manager.CheckPasswordAsync(user, KnownPassword))
                   .ReturnsAsync(true);

        userManager.Setup(manager => manager.CheckPasswordAsync(user, "wrong-password"))
                   .ReturnsAsync(false);

        //. only the credential checks are reached, so the remaining dependencies are not used
        return new LoginService(userManager.Object,
                                null!,
                                null!,
                                TestData.Clock,
                                null!,
                                null!,
                                null!,
                                null!,
                                null!,
                                null!);
    }

    //. both failure cases return the same Auth.InvalidCredentials error
    [Fact]
    public async Task LoginAsync_WhenTheCredentialsFail_ReturnsTheSameErrorForBothCases()
    {
        var service = BuildService();

        var unknownEmail = await service.LoginAsync(new LoginRequestDTO
        {
            Email = "missing@example.com",
            Password = KnownPassword
        });

        var wrongPassword = await service.LoginAsync(new LoginRequestDTO
        {
            Email = KnownEmail,
            Password = "wrong-password"
        });

        Assert.Same(unknownEmail.Error, wrongPassword.Error);
        Assert.Equal(unknownEmail.Error.Code, wrongPassword.Error.Code);
        Assert.Equal(unknownEmail.Error.Description, wrongPassword.Error.Description);
        Assert.Equal(unknownEmail.Error.Type, wrongPassword.Error.Type);
        Assert.Throws<InvalidOperationException>(() => unknownEmail.Value);
        Assert.Throws<InvalidOperationException>(() => wrongPassword.Value);
    }
}
