using DonationHub.Application.Features.Auth.AuthMe;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace DonationHub.Infrastructure.Services
{
    public  class AuthMeService : IAuthMeService
    {
        private readonly ICurrentUserService userService;
        private readonly ILogger<AuthMeService> logger;
        private readonly UserManager<ApplicationUser> userManager;

        public AuthMeService(ICurrentUserService userService,
                             ILogger<AuthMeService> logger,
                             UserManager<ApplicationUser> userManager)
        {
            this.userService = userService;
            this.logger = logger;
            this.userManager = userManager;
        }

        public async Task<ResultValue<UserProfileResponseDTO>> Profile(CancellationToken cancellationToken = default)
        {
            Guid? userId = userService.GetCurrentUserService();
            if(userId is null || userId == Guid.Empty)
            {
                return Result.Failure<UserProfileResponseDTO>(UserErrorMessages.UserNotAuthenticated);
            }

            var user = await userManager.FindByIdAsync(userId.Value.ToString());
            if (user is null) {
                logger.LogWarning("There is something invalid occurred,the user has an id but does not have a record in db.");

                return Result.Failure<UserProfileResponseDTO>(UserErrorMessages.InvalidSomethingOccurred);
            }

            return Result.Success<UserProfileResponseDTO>(new UserProfileResponseDTO
            {
                Email = user.Email,
                FullName = user.FullName,
                UserName = user.UserName
            });
        }
    }
}
