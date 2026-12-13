using DonationHub.Application;
using DonationHub.Application.Authorization;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Options;
using DonationHub.Configurations;
using DonationHub.Domain.Enums;
using DonationHub.ExcecptionHandler;
using DonationHub.Infrastructure;
using DonationHub.Infrastructure.Persistence;
using DonationHub.Infrastructure.Security;
using DonationHub.Infrastructure.Services;
using DonationHub.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlPath = Path.Combine(
        AppContext.BaseDirectory,
        $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml");

    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT bearer token."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });

    
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

//. CORS Registration & Validation & Policy Definition

var corsSettings = builder.Configuration
    .GetSection(CorsOptions.SectionName)
    .Get<CorsOptions>()
    ?? throw new InvalidOperationException("The Cors configuration section is required.");

//. Registering the CORS settings to the DI container with the validations (validation on startup for the project )
//. any invalid configuration will throw an exception and the application will not start
builder.Services.AddOptions<CorsOptions>()
    .Bind(builder.Configuration.GetSection(CorsOptions.SectionName))
    .Validate(settings => settings.IsValid(), //. checking if the cors settings are valid or not
              "CORS must define unique HTTP(S) origins and explicit methods and headers; wildcard values are not allowed.")
    .ValidateOnStart();

//. Binding the CORS settings to the policy name section 
builder.Services.AddCors(options => options.AddPolicy(CorsOptions.PolicyName, policy =>
    policy.WithOrigins(corsSettings.AllowedOrigins)
          .WithMethods(corsSettings.AllowedMethods)
          .WithHeaders(corsSettings.AllowedHeaders)));

//. Localization Register
builder.Services.AddLocalization(options =>
{
    options.ResourcesPath = "Resources";
});

var cultures = new[]
{
    new CultureInfo("en-US"),
    new CultureInfo("ar-EG")
};

var uiCultures = new[]
{
    new CultureInfo("en"),
    new CultureInfo("ar")
};

var options = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en-US"),
    SupportedCultures = cultures,
    SupportedUICultures = uiCultures,

    RequestCultureProviders = [
        new AcceptLanguageHeaderRequestCultureProvider()
        ]
};


// API versions are explicit in the URL (for example, /api/v1/campaigns).
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = false;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

const string AuthRateLimitPolicy = "auth";
const string DonationRateLimitPolicy = "donations";

var rateLimitingSettings = builder.Configuration
    .GetSection(RateLimitingOptions.SectionName)
    .Get<RateLimitingOptions>()
    ?? throw new InvalidOperationException("The RateLimiting configuration section is required.");

//. Registering the Rate Limiting settings to the DI container with the validations (validation on startup for the project ) 
builder.Services.AddOptions<RateLimitingOptions>()
    .Bind(builder.Configuration.GetSection(RateLimitingOptions.SectionName))
    .Validate(settings => settings.IsValid(),
              "Rate-limiting permit limits and windows must be positive, and queue limits cannot be negative.")
    .ValidateOnStart();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString();

        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests",
            Detail = "The request limit has been reached. Try again later.",
            Extensions = { ["code"] = "Common.RateLimited" }
        }, cancellationToken);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: "global",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitingSettings.Global.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitingSettings.Global.WindowSeconds),
                QueueLimit = rateLimitingSettings.Global.QueueLimit,
                AutoReplenishment = rateLimitingSettings.Global.AutoReplenishment
            }));

    options.AddPolicy(AuthRateLimitPolicy, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitingSettings.Auth.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitingSettings.Auth.WindowSeconds),
                QueueLimit = rateLimitingSettings.Auth.QueueLimit,
                AutoReplenishment = rateLimitingSettings.Auth.AutoReplenishment
            }));

    options.AddPolicy(DonationRateLimitPolicy, httpContext =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var partitionKey = string.IsNullOrWhiteSpace(userId)
            ? $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}"
            : $"user:{userId}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitingSettings.Donations.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitingSettings.Donations.WindowSeconds),
                QueueLimit = rateLimitingSettings.Donations.QueueLimit,
                AutoReplenishment = rateLimitingSettings.Donations.AutoReplenishment
            });
    });
});

builder.Services.ConfigureOptions<ConfigureSwaggerOptions>();

//. Registeration for time provider built in class to provide the utc now
//. creating one obect or instace for the whole project life
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);

//. the donation amount limits come from configuration (1.00 and 10,000.00 by default)
builder.Services.AddOptions<DonationOptions>()
                .Bind(builder.Configuration.GetSection(DonationOptions.SectionName))
                .Validate(options => options.MinAmount > 0
                                  && options.MaxAmount >= options.MinAmount,
                          "The donation amount limits are not valid.")
                .ValidateOnStart();

builder.Services.AddLogging();
builder.Services.AddTransient<GlobalExceptionMiddleware>();

//. Register the SavingChangesInterceptor to intercept SaveChanges events
builder.Services.AddScoped<SavingChagnesInterception>();

//. Configuration for Jwt Options
builder.Services
    .AddOptions<JWTSettings>()
    .Bind(builder.Configuration.GetSection("JwtSettings"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

//.Default Scheme
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateAudience = true,
        ValidateIssuer = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
        ValidAudience = builder.Configuration["JwtSettings:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:SecretKEY"])),
        ClockSkew = TimeSpan.Zero,
        RoleClaimType = ClaimTypes.Role
    };
});

//. the ownership policy used by the campaign handlers, the handler is what decides
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.CampaignOwner.ToString(), policy =>
        policy.Requirements.Add(new CampaignOwnershipRequirement()));
});

builder.Services.AddScoped<IAuthorizationHandler, CampaignOwnershipHandler>();

//. register the HttpContext Accessor to let us get the current user in any place
builder.Services.AddHttpContextAccessor();

builder.Services.AddTransient<ICurrentUserService, CurrentUserService>();

builder.Services.AddControllers()
                .AddJsonOptions(options =>
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

//. Registering the Exception Handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

//. Registeration for the IResultErrorHandler and ResultErrorHandler
builder.Services.AddScoped<IResultErrorHandler, ResultErrorHandler>();

var app = builder.Build();

await DatabaseSeeder.SeedAsync(app.Services, app.Configuration);

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();

        foreach (var description in provider.ApiVersionDescriptions)
        {
            options.SwaggerEndpoint(
                $"/swagger/{description.GroupName}/swagger.json",
                description.GroupName.ToUpperInvariant());
        }

    });
    app.MapScalarApiReference(options =>
        options.WithOpenApiRoutePattern("/swagger/v1/swagger.json")); //. we will use scalar to test the APIs
}


app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseExceptionHandler();

app.UseRouting();

app.UseRequestLocalization(options);
app.UseCors(CorsOptions.PolicyName);

//. Authentication first or before the rate limiter to ensure that the user is authenticated before applying rate limiting rules.
app.UseAuthentication();
app.UseRateLimiter(); //. The rate limiter middleware should be placed after authentication and before authorization to ensure that requests are properly authenticated before applying rate limiting rules.
app.UseAuthorization();

app.MapControllers();

app.Run();
