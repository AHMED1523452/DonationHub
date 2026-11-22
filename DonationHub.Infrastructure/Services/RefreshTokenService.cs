
using DonationHub.Application.Factories;
using DonationHub.Application.Features.Auth.RefreshToken;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Services
{
    public class RefreshTokenService : IRefreshTokenService
    { 
        private readonly IUnitOfWork unitOfWork;
        private readonly IHashingService hashing;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly IGenerateJwtToken jwtToken;
        private readonly IModelFactory factory;
        private readonly TimeProvider timeProvider;
        private readonly IOptions<JWTSettings> options;

        public RefreshTokenService(IUnitOfWork  unitOfWork, 
                                   IHashingService hashing,
                                   UserManager<ApplicationUser> userManager, 
                                   IGenerateJwtToken jwtToken,
                                   IModelFactory factory, 
                                   TimeProvider timeProvider,
                                   IOptions<JWTSettings> options)
        {
            this.unitOfWork = unitOfWork;
            this.hashing = hashing;
            this.userManager = userManager;
            this.jwtToken = jwtToken;
            this.factory = factory;
            this.timeProvider = timeProvider;
            this.options = options;
        }
        public async Task<ResultValue<RefreshTokenRequestDTO>> RefreshTokenAsync(RefreshTokenRequestDTO request, CancellationToken cancellationToken)
        {
            var parts = request.refreshToken?.Split('.', 2); ///. the first part is the id for the token

            if (parts is null ||
                         parts.Length != 2 ||
                        !Guid.TryParse(parts[0], out var tokenId) ||
                        string.IsNullOrWhiteSpace(parts[1]))
            {
                return Result.Failure<RefreshTokenRequestDTO>(UserErrorMessages.InvalidRefreshToken);
            }

            var stored = await unitOfWork.Repository<RefreshTokens>()
                .GetByIdAsyncWithoutTracking(t => t.Id == tokenId, cancellationToken);

            if (stored is null || stored.IsRevoked || stored.ExpiresAt < timeProvider.GetUtcNow())
                return Result.Failure<RefreshTokenRequestDTO>(UserErrorMessages.ExpiredRefreshToken);

            var isValid = await hashing.VerifyAsync(stored.TokenHash, parts[1], cancellationToken);
            if (!isValid)
                return Result.Failure<RefreshTokenRequestDTO>(UserErrorMessages.InvalidRefreshToken);

            stored.Revoke(timeProvider.GetUtcNow());

            var user = await userManager.FindByIdAsync(stored.UserId.ToString());
            if (user is null || !user.IsActive || user.IsRevoked)
            {
                await unitOfWork.Repository<RefreshTokens>().EditAsync(stored, cancellationToken);
                await unitOfWork.SavechangesAsync(cancellationToken);
                return Result.Failure<RefreshTokenRequestDTO>(UserErrorMessages.InvalidRefreshToken);
            }

            var roles = await userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "User";

            var newRaw = await jwtToken.GenerateRefreshTokenAsync(user.Id.ToString(), user.Email!, user.UserName, user.FullName, role, cancellationToken);
            var hashed = await hashing.HashTokenOrTextAsync(newRaw, cancellationToken);

            var newRefresh = factory.CreateRefreshToken(user.Id.ToString(),
                                                        hashed,
                                                        tokenId.ToString(),
                                                        timeProvider.GetUtcNow().AddDays(options.Value.RefreshTokenExpiryDays));


            //. First update the record of the stored refresh token or the old  refresh token as revoked 
            await unitOfWork.Repository<RefreshTokens>().EditAsync(stored, cancellationToken);
            
            //. after thta add the new refresh token as a new record
            await unitOfWork.Repository<RefreshTokens>().AddAsync(newRefresh, cancellationToken);
            await unitOfWork.SavechangesAsync(cancellationToken);

            return Result.Success<RefreshTokenRequestDTO>(new RefreshTokenRequestDTO()
            {
                refreshToken = newRefresh.Id + "." + newRaw
            });
        }
    }
}
