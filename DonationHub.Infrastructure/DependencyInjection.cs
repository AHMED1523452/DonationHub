using DonationHub.Application.Interfaces;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Persistence;
using DonationHub.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using DonationHub.Application.Options;

namespace DonationHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        services.AddScoped(typeof(IGenericRepository<>),typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        //. Validation on the settings of the cache options
        services.AddOptions<CacheOptions>()
            .Bind(configuration.GetSection(CacheOptions.SectionName))
            .Validate(options => options.AbsoluteExpirationMinutes > 0
                              && options.SlidingExpirationMinutes > 0
                              && options.SlidingExpirationMinutes <= options.AbsoluteExpirationMinutes,
                      "Cache expiration values must be positive and sliding expiration cannot exceed absolute expiration.")
            .ValidateOnStart();

        //. Configuration with CacheOptions and Redis section in appsettings.json
        var cacheOptions = configuration.GetSection(CacheOptions.SectionName)
                                        .Get<CacheOptions>() ?? new CacheOptions();

        //. Validation on the provider if the porvider redis --> Registeration for redis
        if (string.Equals(cacheOptions.Provider, "Redis", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(cacheOptions.RedisConnection))
                throw new InvalidOperationException("Cache:RedisConnection is required when Cache:Provider is Redis.");

            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = cacheOptions.RedisConnection;
                options.InstanceName = cacheOptions.InstanceName;
            });
            services.AddSingleton<ICacheService, DistributedCacheService>();
        }
        else if (string.Equals(cacheOptions.Provider, "Memory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddMemoryCache();
            services.AddSingleton<ICacheService, MemoryCacheService>();
        }
        else
            throw new InvalidOperationException("Cache:Provider must be either 'Memory' or 'Redis'.");

        services.AddScoped<ICampaignCacheInvalidator, CampaignCacheInvalidator>();
        services.AddScoped<IDonationCacheInvalidator, DonationCacheInvalidator>();


        services.AddTransient<IHashingService, HashingService>();
        services.AddTransient<IUserService, UserService>();
        services.AddTransient<IRegisterService, RegisterService>();
        services.AddTransient<ILoginService, LoginService>();
        services.AddTransient<IAuthMeService, AuthMeService>();
        services.AddTransient<IRefreshTokenService, RefreshTokenService>();
        services.AddTransient<ICreateAdminOrStaffService, CreateAdminOrStaffService>();

        services.AddSingleton<IAppLocalizer, AppLocalizer>();
        services.AddScoped<SavingChagnesInterception>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            options.UseSqlServer(connectionString)
                   .AddInterceptors(serviceProvider.GetRequiredService<SavingChagnesInterception>()));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        //. registeration for the Application user settings and password charaters rules, the email must be unique
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequiredUniqueChars = 0;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;

            options.User.RequireUniqueEmail = true; ///. Unique email
        }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

        services.AddTransient<IGenerateJwtToken, GenerateJwtToken>();

        return services;
    }
}
