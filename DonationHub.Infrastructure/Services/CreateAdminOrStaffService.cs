
using DonationHub.Application.Features.Auth.CreateAdminOrStaff;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace DonationHub.Infrastructure.Services
{
    public class CreateAdminOrStaffService : ICreateAdminOrStaffService
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly RoleManager<IdentityRole<Guid>> roleManager;
        private readonly TimeProvider timeProvider;
        private readonly ILogger<CreateAdminOrStaffService> logger;

        public CreateAdminOrStaffService(UserManager<ApplicationUser> userManager,
                                         RoleManager<IdentityRole<Guid>> roleManager,
                                         TimeProvider timeProvider,
                                         ILogger<CreateAdminOrStaffService> logger)
        {
            this.userManager = userManager;
            this.roleManager = roleManager;
            this.timeProvider = timeProvider;
            this.logger = logger;
        }

        public async Task<ResultValue<CreateAdminOrStaffResponseDTO>> CreateAsync(
            CreateAdminOrStaffCommand command,
            CancellationToken cancellationToken = default)
        {

            //. first we will valdiate the duplication (it's impossible to be not null)
            if (await userManager.FindByEmailAsync(command.Email) is not null)
                return Result.Failure<CreateAdminOrStaffResponseDTO>(UserErrorMessages.EmailAlreadyExist);

            //. validating duplication for the user name (should be existing in front too) 
            if (await userManager.FindByNameAsync(command.UserName) is not null)
                return Result.Failure<CreateAdminOrStaffResponseDTO>(UserErrorMessages.UserNameAlreadyTaken);

            //. validating if the role that the admin provided is existing 
            var role = await roleManager.FindByNameAsync(command.Role.ToString());
            if (role is null)
            {
                logger.LogError("The role {Role} is not configured.", command.Role);
                return Result.Failure<CreateAdminOrStaffResponseDTO>(UserErrorMessages.RoleNotConfigured);
            }

            var language = command.PreferredLanguage ?? PreferredLanguage.en;

            var user = new ApplicationUser
            {
                UserName = command.UserName,
                FullName = command.FullName,
                Email = command.Email,
                preferredLanguage = language.ToString(),
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = timeProvider.GetUtcNow().UtcDateTime
            };

            var createResult = await userManager.CreateAsync(user, command.Password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
                return Result.Failure<CreateAdminOrStaffResponseDTO>(UserErrorMessages.InvalidSomethingOccurred);
            }

            var roleResult = await userManager.AddToRoleAsync(user, role.Name!);
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                var errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
                return Result.Failure<CreateAdminOrStaffResponseDTO>(UserErrorMessages.InvalidSomethingOccurred);
            }

            logger.LogInformation("Created the {Role} account {Email}.", role.Name, command.Email);


            return Result.Success<CreateAdminOrStaffResponseDTO>(new CreateAdminOrStaffResponseDTO
            {
                Id = user.Id,
                UserName = user.UserName,
                FullName = user.FullName,
                Email = user.Email,
                Role = role.Name,
                PreferredLanguage = user.preferredLanguage
            });
        }
    }
}
