

using System.Security.Claims;

namespace DonationHub.Application.Interfaces
{
    public interface ICurrentUserService
    {
       ClaimsPrincipal User { get; }
       Guid GetCurrentUserService();
       
       string? UserIP();
       
       string? Email();
    }
}
