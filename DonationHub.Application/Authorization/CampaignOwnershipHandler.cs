using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace DonationHub.Application.Authorization
{
    //. public so the api project can register it with the authorization pipeline
    public class CampaignOwnershipHandler : AuthorizationHandler<CampaignOwnershipRequirement, Campaign>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
                                                       CampaignOwnershipRequirement requirement,
                                                       Campaign resource)
        {
            if (context.User.IsInRole(Roles.Admin.ToString()))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            //. the claim is a string, so it is parsed before comparing the identifiers
            if (Guid.TryParse(userId, out var ownerId) && resource.OwnerId == ownerId)
                context.Succeed(requirement);

            return Task.CompletedTask;
        }
    }
}
