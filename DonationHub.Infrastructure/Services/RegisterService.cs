
using DonationHub.Application.Features.Auth.Register;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace DonationHub.Infrastructure.Services
{
    public class RegisterService : IRegisterService
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly RoleManager<IdentityRole<Guid>> roleManager;
        private readonly TimeProvider timeProvider;
        private readonly IGenerateJwtToken jwtToken;
        private readonly ILogger<RegisterService> logger;

        public RegisterService(UserManager<ApplicationUser> userManager,
                               RoleManager<IdentityRole<Guid>> roleManager,
                               TimeProvider timeProvider,
                               IGenerateJwtToken jwtToken,
                               ILogger<RegisterService> logger)
        {
            this.userManager = userManager;
            this.roleManager = roleManager;
            this.timeProvider = timeProvider;
            this.jwtToken = jwtToken;
            this.logger = logger;
        }

        public async Task<ResultValue<RegisterResponseDTO>> RegisterDonorAsync(
            RegisterRequestDTO request,
            CancellationToken cancellationToken = default)
        {
            var existing = await userManager.FindByEmailAsync(request.Email);
            if (existing is not null)
                return Result.Failure<RegisterResponseDTO>(UserErrorMessages.EmailAlreadyExist);

            var user = new ApplicationUser
            {
                Email = request.Email,
                CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
                FullName = request.FullName,
                UserName = request.UserName,
                preferredLanguage = (request.PreferredLanguage ?? Domain.Enums.PreferredLanguage.en).ToString()
            };

            var create = await userManager.CreateAsync(user, request.Password);
            if (!create.Succeeded)
            {
                //. logging the identity errors and returning the unified message
                logger.LogWarning("Creating the user {Email} failed: {Errors}",
                                  request.Email,
                                  string.Join("; ", create.Errors.Select(e => e.Description)));

                return Result.Failure<RegisterResponseDTO>(UserErrorMessages.InvalidSomethingOccurred);
            }

            //.Validation for existing role or not
            if (!await roleManager.RoleExistsAsync("Donor"))
            {
                logger.LogError("The role not found.");
                await userManager.DeleteAsync(user);
                return Result.Failure<RegisterResponseDTO>(UserErrorMessages.RoleNotConfigured);
            }

            var roleResult = await userManager.AddToRoleAsync(user, "Donor");
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                logger.LogWarning("Assigning the Donor role to {Email} failed: {Errors}",
                                  request.Email,
                                  string.Join("; ", roleResult.Errors.Select(e => e.Description)));

                return Result.Failure<RegisterResponseDTO>(UserErrorMessages.InvalidSomethingOccurred);
            }

            var accessToken = await jwtToken.GenerateAccessTokenAsync(user.Id.ToString(),
                                                                       request.Email,
                                                                       request.UserName,
                                                                       request.FullName,
                                                                       "Donor",
                                                                       cancellationToken);
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                logger.LogError("Acess token wasn't created successfully.");
                await userManager.DeleteAsync(user);
                return Result.Failure<RegisterResponseDTO>(UserErrorMessages.AccessTokenNotCreated);
            }

            return Result.Success<RegisterResponseDTO>(new RegisterResponseDTO()
            {
                Email = request.Email,
                UserName = request.UserName,
                FullName = request.FullName,
                AccessToken = accessToken
            });
        }
    }
}
