using System.Security.Claims;
using DonationHub.Application.Interfaces;

namespace DonationHub.Applications.Tests.TestSupport;

public sealed class FakeCurrentUserService : ICurrentUserService
{
    public Guid UserId { get; set; } = Guid.NewGuid();

    //. the same name identifier claim the real CurrentUserService reads from the token
    public ClaimsPrincipal User => new(new ClaimsIdentity(
        new[] { new Claim(ClaimTypes.NameIdentifier, UserId.ToString()) }, "Test"));

    public string? Ip { get; set; } = "127.0.0.1";

    public string? UserEmail { get; set; } = "admin@example.com";

    public Guid GetCurrentUserService() => UserId;

    public string? UserIP() => Ip;

    public string? Email() => UserEmail;
}
