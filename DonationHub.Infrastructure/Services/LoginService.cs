using DonationHub.Application.Factories;
using DonationHub.Application.Features.Auth.Login;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Services
{
    public class LoginService : ILoginService
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly RoleManager<IdentityRole<Guid>> roleManager;
        private readonly SignInManager<ApplicationUser> signInManager;
        private readonly TimeProvider timeProvider;
        private readonly IGenerateJwtToken jwtToken;
        private readonly IModelFactory modelFactory;
        private readonly IHashingService hashing;
        private readonly IOptions<JWTSettings> options;
        private readonly IUnitOfWork unitOfWork;
        private readonly ICurrentUserService currentUser;

        public LoginService(UserManager<ApplicationUser>userManager,
                            RoleManager<IdentityRole<Guid>> roleManager, 
                            SignInManager<ApplicationUser> signInManager,
                            TimeProvider timeProvider, 
                            IGenerateJwtToken jwtToken,
                            IModelFactory modelFactory,
                            IHashingService hashing, 
                            IOptions<JWTSettings> options,
                            IUnitOfWork unitOfWork,
                            ICurrentUserService currentUser)
        {
            this.userManager = userManager;
            this.roleManager = roleManager;
            this.signInManager = signInManager;
            this.timeProvider = timeProvider;
            this.jwtToken = jwtToken;
            this.modelFactory = modelFactory;
            this.hashing = hashing;
            this.options = options;
            this.unitOfWork = unitOfWork;
            this.currentUser = currentUser;
        }
        public async Task<ResultValue<LoginResponseDTO>> LoginAsync(LoginRequestDTO request, CancellationToken cancellationToken = default)
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user is null)
                return Result.Failure<LoginResponseDTO>(UserErrorMessages.InvalidCredentials);

            var valid = await userManager.CheckPasswordAsync(user, request.Password);
            if (!valid)
                return Result.Failure<LoginResponseDTO>(UserErrorMessages.InvalidCredentials);

            if (user.IsRevoked || !user.IsActive)
                return Result.Failure<LoginResponseDTO>(UserErrorMessages.AccountNotAllowed);

            // Require email confirmation
            if (!user.EmailConfirmed)
                return Result.Failure<LoginResponseDTO>(UserErrorMessages.EmailNotVerified);

            var roles = await userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "User";

            var access = await jwtToken.GenerateAccessTokenAsync(user.Id.ToString(), user.Email, user.UserName, user.FullName, role, cancellationToken);

            var refreshToken = await jwtToken.GenerateRefreshTokenAsync(user.Id.ToString(), user.Email, user.UserName, user.FullName, role, cancellationToken);

            var refreshTokenHashed = await hashing.HashTokenOrTextAsync(refreshToken, cancellationToken);

            var refreshEntity = modelFactory.CreateRefreshToken(user.Id.ToString(), refreshTokenHashed ?? throw new ArgumentNullException(nameof(refreshTokenHashed))
                                                                                  , null, timeProvider.GetUtcNow().AddDays(options.Value.RefreshTokenExpiryDays));

            await unitOfWork.Repository<RefreshTokens>().AddAsync(refreshEntity, cancellationToken);
            await unitOfWork.SavechangesAsync(cancellationToken);

            return Result.Success<LoginResponseDTO>(new LoginResponseDTO()
            {
                AccessToken = access,
                RefreshToken = $"{refreshEntity.Id}.{refreshToken}"
            });
        }

        public async Task<Result> LogoutAsync(string refreshToken ,
                                              CancellationToken cancellationToken = default)
        {
            var instance = unitOfWork.Repository<RefreshTokens>();

            var parts = refreshToken?.Split('.', 2); ///. the first part is the id for the token

            if (parts is null ||
                         parts.Length != 2 ||
                        !Guid.TryParse(parts[0], out var tokenId) ||
                        string.IsNullOrWhiteSpace(parts[1]))
            {
                return Result.Failure(UserErrorMessages.InvalidRefreshToken);
            }

            var stored = await instance
                .GetByIdAsyncWithoutTracking(t => t.Id == tokenId && !t.IsRevoked,cancellationToken);

            if (stored is null)
                return Result.Failure(UserErrorMessages.ExpiredRefreshToken);

            var isValid = await hashing.VerifyAsync(stored.TokenHash, parts[1], cancellationToken);
            if (!isValid)
                return Result.Failure(UserErrorMessages.InvalidRefreshToken);

            await unitOfWork.Repository<RefreshTokens>()
                                       .ExecuteEditAsync(token => token.UserId == currentUser.GetCurrentUserService().ToString()  
                                                               && !token.IsRevoked,
                                                         setters => setters.SetProperty(token => token.IsRevoked, true)
                                                                           .SetProperty(token => token.RevokedAt, timeProvider.GetUtcNow().UtcDateTime),
                                                         cancellationToken);

            return Result.Success();
        }
    }
}
