# DonationHub

A donation and fundraising campaign API built with ASP.NET Core Web API and Clean Architecture.

DonationHub is a backend for managing fundraising campaigns and the donations made to them. It is written as a
reference for the way I build services now: a domain model that owns its own rules, one handler per use case,
a single result type instead of exceptions for expected failures, and infrastructure that is wired in from the
outside rather than reached for from the inside.

The work is organised in three sprints, and the sections below follow them:

| Sprint | Scope | Status |
|---|---|---|
| Sprint 1 | Solution layout, domain model, EF Core persistence, concurrency and time | Done |
| Sprint 2 | Identity, JWT and refresh tokens, roles, policies, campaign ownership | Done |
| Sprint 3 | Business rules, the paged list contract, validation and error handling | Done |
| Next | Stripe checkout, webhook ingestion, idempotent request replay | Entities modelled, integration not built |

## Table of contents

- [Stack](#stack)
- [Solution layout](#solution-layout)
- [Architecture](#architecture)
- [Domain model](#domain-model)
- [Sprint 1 - Foundation](#sprint-1---foundation)
  - [Money value object](#money-value-object)
  - [Persistence and concurrency](#persistence-and-concurrency)
  - [Soft delete](#soft-delete)
  - [Time](#time)
- [Sprint 2 - Authentication and security](#sprint-2---authentication-and-security)
  - [Identity](#identity)
  - [Tokens](#tokens)
  - [Roles and policies](#roles-and-policies)
  - [Campaign ownership](#campaign-ownership)
- [Sprint 3 - Application layer](#sprint-3---application-layer)
  - [CQRS with MediatR](#cqrs-with-mediatr)
  - [Result pattern](#result-pattern)
  - [Validation](#validation)
  - [Business rules](#business-rules)
  - [The list contract](#the-list-contract)
  - [Error handling and ProblemDetails](#error-handling-and-problemdetails)
- [Endpoints](#endpoints)
- [Request and response examples](#request-and-response-examples)
- [Caching](#caching)
- [Localization](#localization)
- [Configuration](#configuration)
- [Donations and payments](#donations-and-payments)
- [Running locally](#running-locally)
- [Tests](#tests)
- [Roadmap](#roadmap)
- [Placeholders](#placeholders)

## Stack

| Area | Choice |
|---|---|
| Runtime | .NET 10 (`net10.0`), C# 14, nullable reference types enabled |
| Web | ASP.NET Core Web API, controllers, `System.Text.Json` |
| Messaging | MediatR 14.2.0 (requests, handlers, pipeline behaviors) |
| Validation | FluentValidation 12.2.0 |
| Data | EF Core 10.0.16, SQL Server provider, code-first migrations |
| Identity | ASP.NET Core Identity, `IdentityUser<Guid>`, `IdentityRole<Guid>` |
| Auth | JWT bearer (HS256), refresh tokens hashed with BCrypt.Net-Next |
| Caching | `IMemoryCache` or Redis (`IDistributedCache`), selected by configuration |
| API surface | API versioning in the URL (`Asp.Versioning.Mvc`), Swagger + Scalar UI |
| Resilience | Built-in rate limiting (fixed window), CORS policy, global exception handling |
| Tests | xUnit 2.9.3, Moq 4.20.72, coverlet |

## Solution layout

The solution file is `DonationHub.slnx` (the XML solution format) and contains six projects:

```text
DonationHub.slnx
│
├── DonationHub/                        API layer - HTTP only
│   ├── Configurations/                 CorsOptions, RateLimitingOptions, Swagger versioning
│   ├── Controllers/                    Auth, Campaign, Category, Donation, AdminDonation
│   ├── ExcecptionHandler/              ResultErrorHandler, GlobalExceptionHandler, ProblemResponseDetails
│   ├── Middleware/                     GlobalExceptionMiddleware (timing + last-resort catch)
│   ├── Properties/launchSettings.json
│   ├── Program.cs
│   └── appsettings.json
│
├── DonationHub.Application/            Use cases - no EF, no HTTP types it does not need
│   ├── Authorization/                  CampaignOwnershipRequirement + handler
│   ├── Behaviors/                      ValidationBehavior
│   ├── CustomErrors/                   Campaign/Category/Donation/User error messages, ValidationErrors
│   ├── Factories/                      IModelFactory + ModelFactory (entity creation + timestamps)
│   ├── Features/
│   │   ├── Auth/                       Register, Login, RefreshToken, Logout, AuthMe, CreateAdminOrStaff
│   │   ├── Campaign/                   Create, Update, Delete, GetById, GetCampaigns,
│   │   │                               GetMineCampaigns, GetSuccessStories, CampaignCacheKeys
│   │   ├── Category/                   Create, Update, Delete, GetById, GetCategories
│   │   └── Donation/                   Create, GetById, GetDonations, GetMineDonations,
│   │                                   MarkDonationSucceeded, DonationCacheKeys
│   ├── Interfaces/                     IUnitOfWork, IGenericRepository, ICacheService, ICurrentUserService, ...
│   ├── Localization/                   SharedResource marker class
│   ├── Options/                        CacheOptions, DonationOptions
│   ├── Patterns/                       PaginatedResult<T>, PaginationMetadata
│   ├── Resources/Localization/         SharedResource.resx, SharedResource.ar.resx
│   └── DependencyInjection.cs
│
├── DonationHub.Domain/                 Entities, value objects, enums, Result
│   ├── Common/                         Result, ResultValue<T>, Error, ErrorTypes, Guard
│   ├── Entities/                       Campaign, Category, Donation, Money, PaymentAttempt,
│   │                                   ProcessedStripeEvent, IdempotencyRecord, RefreshTokens,
│   │                                   BaseEntity, SoftDeletable, ValueObject
│   ├── Enums/                          CampaignStatus, DonationStatus, PaymentAttemptStatus,
│   │                                   CurrencyValues, Roles, Policies, PreferredLanguage
│   └── Interfaces/                     ISoftDeletable
│
├── DonationHub.Infrastructure/         Everything that talks to the outside
│   ├── Identity/                       ApplicationUser
│   ├── Migrations/                     Three migrations + model snapshot
│   ├── Persistence/
│   │   ├── Configurations/             One IEntityTypeConfiguration per entity
│   │   ├── AppDbContext.cs
│   │   └── DatabaseSeeder.cs
│   ├── Security/                       JWTSettings
│   ├── Services/                       Repositories, UnitOfWork, JWT, hashing, cache, localizer, ...
│   └── DependencyInjection.cs
│
├── DonationHub.Domain.Tests/           Entity and value object rules (no mocks)
└── DonationHub.Applications.Tests/     Handlers, validators, behaviors (fakes + Moq)
```

Dependencies point inwards only: `Domain` references nothing, `Application` references `Domain`,
`Infrastructure` references `Application` and `Domain`, and the API project references `Application` and
`Infrastructure` to compose them.

## Architecture

| Layer | Owns | Does not own |
|---|---|---|
| Domain | Invariants, state transitions, monetary rules, the `Result` type | Persistence, HTTP, DI |
| Application | One handler per use case, validation, caching decisions, error catalogue | SQL, EF specifics, token mechanics |
| Infrastructure | EF Core, Identity stores, JWT creation, hashing, cache implementations, localizer | Business rules |
| API | Routing, authorization attributes, HTTP status codes, ProblemDetails shaping | Business decisions |

Two things are worth calling out because they are deliberate:

- **Handlers never touch `DbContext`.** They go through `IUnitOfWork` and `IGenericRepository<T>`, so a handler
  test needs no database.
- **Entities are never constructed by handlers.** `IModelFactory` creates them and stamps `CreatedAt`/`UpdatedAt`
  from `TimeProvider`, which keeps the clock in one place.

The request pipeline, as it is actually wired in `Program.cs`:

```mermaid
flowchart TD
    A[HTTP request] --> B[UseHttpsRedirection]
    B --> C[GlobalExceptionMiddleware]
    C --> D[UseExceptionHandler / GlobalExceptionHandler]
    D --> E[UseRouting]
    E --> F[UseRequestLocalization<br/>Accept-Language]
    F --> G[UseCors]
    G --> H[UseAuthentication<br/>JWT bearer]
    H --> I[UseRateLimiter<br/>global / auth / donations]
    I --> J[UseAuthorization<br/>roles + CampaignOwner policy]
    J --> K[Controller]
    K --> L[IMediator.Send]
    L --> M[ValidationBehavior<br/>FluentValidation]
    M -->|invalid| N[Result.Failure ValidationErrors]
    M -->|valid| O[Handler]
    O --> P[IUnitOfWork / IGenericRepository]
    O --> Q[ICacheService]
    P --> R[(SQL Server)]
    Q --> S[(Memory or Redis)]
    N --> T[ResultErrorHandler]
    O --> T
    T --> U[ProblemDetails 4xx/5xx]
    O --> V[Result / ResultValue]
    V --> W[200 / 201 / 204]
```

## Domain model

Four aggregates matter at runtime, and four supporting records exist around them.

```mermaid
erDiagram
    ApplicationUser ||--o{ Campaign : "owns (OwnerId / CreatedByUserId)"
    Category ||--o{ Campaign : "classifies"
    Campaign ||--o{ Donation : "receives"
    Donation ||--o{ PaymentAttempt : "attempted through"
    ApplicationUser ||--o{ RefreshTokens : "holds"
    ApplicationUser ||--o{ IdempotencyRecord : "keys"
    ApplicationUser ||--o{ Donation : "gives (CreatedByUserId)"

    Campaign {
        Guid Id PK
        Guid OwnerId
        Guid CategoryId FK
        string TitleAr
        string TitleEn
        Money GoalAmount "Amount + Currency columns"
        decimal RaisedAmount
        DateTime EndDate
        string Status "Active | Completed | Expired"
        bytes RowVersion
        bool IsDeleted
    }
    Category {
        Guid Id PK
        string NameAr
        string NameEn
        string DescriptionAr
        string DescriptionEn
    }
    Donation {
        Guid Id PK
        Guid CampaignId FK
        Money Amount "Amount + Currency columns"
        string Status "Pending | Succeeded | Failed"
        DateTimeOffset CreatedAt
        DateTime CompleteAt
        string ReceiptNumber
        string ReceiptFileName
    }
    PaymentAttempt {
        Guid Id PK
        Guid DonationId FK
        string StripeCheckoutSessionId
        string StripePaymentIntentId
        Money Amount
        string Status
        string FailureCode
    }
    ProcessedStripeEvent {
        Guid EventId PK
        string Type
        DateTimeOffset ProcessedAt
    }
    IdempotencyRecord {
        Guid Key PK
        string UserId
        string RequestHash
        string ResponseBody
        string ResponseStatusCode
    }
    RefreshTokens {
        Guid Id PK
        string UserId
        string TokenHash
        string ReplacedByTokenId
        bool IsRevoked
        DateTimeOffset ExpiresAt
    }
```

`BaseEntity` carries the audit columns every aggregate shares: `CreatedAt`, `UpdatedAt`, `CreatedByUserId`,
`CreatedByIP`, `IsActive`, `IsArchieved`. `SoftDeletable` adds `IsDeleted` and `DeletedAt` plus `Delete()` and
`UndoDelete()`.

## Sprint 1 - Foundation

### Money value object

Money is never a bare `decimal`. `Money` is a value object holding an amount and a currency, and it is mapped as
an EF owned type so both live in the same table as two columns.

```csharp
public class Money : ValueObject
{
    public decimal Amount { get; }
    public CurrencyValues currency { get; } = CurrencyValues.USD;

    public Money(decimal amount, CurrencyValues currency)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount must be greater than 0.");

        if (!Enum.IsDefined(currency))
            throw new ArgumentOutOfRangeException(nameof(currency), currency, "Currency is not supported.");

        Amount = amount;
        this.currency = currency;
    }

    public override IEnumerable<object> GetAtomicValues()
    {
        yield return Amount;
        yield return currency;
    }
}
```

`ValueObject` implements equality over `GetAtomicValues()`, so two `Money` instances with the same amount and
currency are equal, and `GetHashCode` is built from the same values. Supported currencies are `EGP`, `USD` and
`SAR` (`CurrencyValues`).

Mapping for the campaign goal:

```csharp
builder.OwnsOne(campaign => campaign.GoalAmount, money =>
{
    money.Property(value => value.Amount)
        .HasColumnName("GoalAmount")
        .HasPrecision(18, 2)
        .IsRequired();

    money.Property(value => value.currency)
        .HasColumnName("Currency")
        .HasConversion<string>()
        .HasMaxLength(3)
        .IsRequired();
});
```

Every monetary column is `decimal(18,2)`, and the currency is stored as its enum name rather than its ordinal, so
the data stays readable in the database.

### Persistence and concurrency

- **Code first.** Three migrations: `updatesInModelsRelations`, `UpdatesInDateTimeColumns`, `AddDonationFlow`.
- **One configuration class per entity** in `Infrastructure/Persistence/Configurations`, applied with
  `modelBuilder.ApplyConfigurationsFromAssembly(...)`. Column lengths, precision, indexes, delete behaviour and
  query filters all live there, not in attributes scattered over the entities.
- **Deletes are restricted, not cascaded.** `Campaign -> Category`, `Donation -> Campaign` and
  `PaymentAttempt -> Donation` are all `DeleteBehavior.Restrict`. A category with campaigns cannot disappear
  underneath them.
- **Indexes** exist on `Campaigns.CategoryId`, `Donations.CampaignId`, `Categories.NameAr`, `Categories.NameEn`,
  and unique indexes on `Donations.ReceiptNumber` (filtered, `IS NOT NULL`), `PaymentAttempts.StripeCheckoutSessionId`,
  `RefreshTokens.TokenHash` and `IdempotencyRecords(UserId, RequestHash)`.
- **A database check constraint** backs the donation range:
  `CK_Donations_Amount_Range: [Amount] >= 1.00 AND [Amount] <= 10000.00`.

Optimistic concurrency uses SQL Server `rowversion` on `Campaign`:

```csharp
[Timestamp]
public byte[] RowVersion { get; private set; } = null!;
```

```csharp
builder.Property(campaign => campaign.RowVersion).IsRowVersion();
```

The client reads a campaign, gets `rowVersion` back as a base64 string, and must send it back on update. The
handler compares it to the tracked entity before doing any work:

```csharp
if (requestDTO.RowVersion is null || !campaign.RowVersion.SequenceEqual(requestDTO.RowVersion))
    return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.ConcurrencyConflict);
```

The comparison catches the stale read. The `SaveChangesAsync` call is also wrapped, because another writer can
still win between the check and the save:

```csharp
try
{
    await unitOfWork.SavechangesAsync(cancellationToken);
}
catch (DbUpdateConcurrencyException)
{
    return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.ConcurrencyConflict);
}
```

Both paths return the same `409` with code `Campaign.ConcurrencyConflict`. `MarkDonationSucceeded` takes the
other approach, since a donation confirmation must not be lost: it retries up to three times, reloading the
conflicting entries and re-applying the change to the campaign.

### Soft delete

`SoftDeletable` exposes `IsDeleted` and `DeletedAt` with a private setter, plus `Delete(DateTimeOffset?)` and
`UndoDelete()`. Handlers call `campaign.Delete(timeProvider.GetUtcNow())` rather than removing rows.

A `SaveChangesInterceptor` makes that hard to bypass: any entry in state `Deleted` that implements
`ISoftDeletable` is flipped to `Modified` and marked deleted instead.

```csharp
foreach (var entry in context.ChangeTracker.Entries<ISoftDeletable>())
{
    if (entry.State is not EntityState.Deleted)
        continue;

    entry.State = EntityState.Modified;
    entry.Entity.Delete();

    entry.Property(nameof(ISoftDeletable.IsDeleted)).IsModified = true;
    entry.Property(nameof(ISoftDeletable.DeletedAt)).IsModified = true;
}
```

The same interceptor stamps the audit columns: on insert it sets `CreatedAt`, `UpdatedAt`, `CreatedByUserId` and
`CreatedByIP` from the current user; on update it refreshes `UpdatedAt` and pins the created-* columns so they
cannot be overwritten.

Reads exclude deleted rows through query filters, one per aggregate:

```csharp
builder.HasQueryFilter(campaign => !campaign.IsDeleted && campaign.IsActive && !campaign.IsArchieved);
```

Entities that are not `SoftDeletable` (`IdempotencyRecord`, `ProcessedStripeEvent`, `RefreshTokens`) have their
own filters where one makes sense, such as `!op.IsRevoked && op.ExpiresAt > DateTimeOffset.UtcNow` on refresh
tokens. The one place that deliberately sees deleted rows is category update, which passes
`ignoreQueryFilters: true` so a deactivated category can be edited back.

### Time

`TimeProvider` is registered once as `TimeProvider.System` and injected everywhere a timestamp is needed:
handlers, `ModelFactory`, the interceptor, the seeder. Tests substitute a fixed provider, which is why rules like
"the end date must be in the future" and "days left" are testable without sleeping.

## Sprint 2 - Authentication and security

### Identity

`ApplicationUser : IdentityUser<Guid>` adds the profile columns the API needs:

```csharp
public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public string preferredLanguage { get; set; } = "en";
    public bool IsActive { get; set; } = true;
    public bool IsRevoked { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

Roles are `IdentityRole<Guid>` and are seeded with fixed identifiers from configuration, so role ids are stable
across environments:

| Role | Purpose |
|---|---|
| `Admin` | Creates categories and campaigns, sees every donation, confirms donations |
| `CampaignManager` | Sees the campaigns it owns through `GET /campaigns/mine` |
| `Donor` | Registers publicly, donates, reads its own donations |

The password policy is set explicitly rather than left at defaults: minimum length 8, at least one digit, one
lowercase and one uppercase letter, non-alphanumeric not required, unique email required.

```csharp
options.Password.RequiredUniqueChars = 0;
options.Password.RequireNonAlphanumeric = false;
options.Password.RequiredLength = 8;
options.Password.RequireDigit = true;
options.Password.RequireLowercase = true;
options.Password.RequireUppercase = true;
options.User.RequireUniqueEmail = true;
```

Users are excluded from queries once revoked (`builder.HasQueryFilter(user => !user.IsRevoked)`), and login
additionally refuses revoked or inactive accounts and unconfirmed email addresses, each with its own error code
(`User.Forbidden` with `AccountNotAllowed` or `EmailNotVerified`).

The seeded administrator is created at startup by `DatabaseSeeder.SeedAsync`, which is idempotent: it looks the
account up by email first, and if it exists it logs and returns. The password is never in source control, it is
read from configuration (`Seed:Admin:Password`) and the seeder throws a message naming the exact
`dotnet user-secrets` command when it is missing.

### Tokens

Access tokens are JWTs signed with HS256. Claims written:

| Claim | Value |
|---|---|
| `sub` | user id (GUID) |
| `email` | user email |
| `preferred_username` | username |
| `name` | full name |
| `ClaimTypes.NameIdentifier` | user id, so `FindFirstValue(ClaimTypes.NameIdentifier)` works everywhere |
| `ClaimTypes.Role` | the user's role |

Validation is strict: issuer, audience, signing key and lifetime all validated, `ClockSkew = TimeSpan.Zero` (a
token is expired when it says it is), and `RoleClaimType = ClaimTypes.Role` so `[Authorize(Roles = "...")]`
works with the claim shape above.

Lifetimes come from `JwtSettings`: `ExpiryMinutes` 15 for the access token, `RefreshTokenExpiryDays` 7 for the
refresh token.

Refresh tokens are stored, not trusted blindly:

- The raw token is never stored. `IHashingService.HashTokenOrTextAsync` hashes it with BCrypt, and only the hash
  goes into `RefreshTokens.TokenHash` (unique index).
- The client receives `"{id}.{rawToken}"`, so a lookup is a primary key read followed by a hash verification.
  That is what keeps the refresh path from needing a table scan.
- Rotation is real: `RefreshTokenService` verifies the presented token, revokes the stored row
  (`IsRevoked = true`, `RevokedAt`), and issues a new one with `ReplacedByTokenId` pointing at the old row.
- Reuse of a revoked or expired token is rejected with `Token.Unauthorized`, and the entity refuses to be
  constructed with an expiry that is not after its creation time.
- Logout revokes every active token for the caller in a single `ExecuteUpdateAsync`, without loading them.

### Roles and policies

Role checks are attributes on the controllers, so the intent is readable from the route table:

```csharp
[Authorize(Roles = "Admin")]                        // campaign and category writes
[Authorize(Roles = "Admin,CampaignManager")]        // GET /campaigns/mine
[Authorize]                                         // donations, /auth/me, /auth/logout
[AllowAnonymous]                                    // register, login, refresh, public reads
```

One policy exists beyond roles, because a role alone is not enough for a campaign:

```csharp
options.AddPolicy(Policies.CampaignOwner.ToString(), policy =>
    policy.Requirements.Add(new CampaignOwnershipRequirement()));
```

### Campaign ownership

`CampaignOwnershipHandler` is a resource-based authorization handler, which is what makes it more than a role
check: it is handed the actual `Campaign` and decides from it.

```csharp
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

        if (Guid.TryParse(userId, out var ownerId) && resource.OwnerId == ownerId)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
```

Update and delete call it with the loaded entity before changing anything:

```csharp
var authValidation = await authService.AuthorizeAsync(userService.User,
                                                      campaign,
                                                      Policies.CampaignOwner.ToString());

if (!authValidation.Succeeded)
    return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.NotFound);
```

The failure is reported as `404 Not Found`, not `403 Forbidden`. A caller who may not touch a campaign should not
learn that it exists. Ownership itself is never read from the request body or the query string: the owner comes
from `ICurrentUserService.GetCurrentUserService()`, which parses the `NameIdentifier` claim.

## Sprint 3 - Application layer

### CQRS with MediatR

Every use case is a request plus a handler, and the folder name is the use case:

```text
Features/Campaign/CreateCampaign/
├── CreateCampaignCommand.cs              the request (record, carries the DTO)
├── CreateCampaignRequestDTO.cs           the HTTP payload
├── CreateCampaignCommandValidator.cs     validates the command (delegates to the DTO validator)
├── CreateCampaignRequestValidator.cs     validates the payload
└── CreateCampaignHandler.cs              the use case
```

Commands return `Result` or `ResultValue<T>`; queries that list return `PaginatedResult<T>`. There is no
`ICommand`/`IQuery` marker interface, because the return type already says what the request is for and MediatR
only needs `IRequest<TResponse>`.

Handlers are thin by design. `LoginHandler`, `RegisterHandler`, `AuthMeHandler` and `CreateAdminOrStaffHandler`
delegate to an application interface implemented in Infrastructure, because those flows are Identity flows.
Campaign, category and donation handlers hold the logic themselves.

### Result pattern

Expected failures are values, not exceptions. `Result` carries either success or an `Error`:

```csharp
public class Error(string Code,
                   string Description,
                   ErrorTypes? type,
                   string? localizationKey = null,
                   object[]? messageArguments = null)
```

Each error has four useful parts:

| Part | Example | Used for |
|---|---|---|
| `Code` | `Campaign.ConcurrencyConflict` | a stable machine-readable code for clients and logs |
| `Description` | `The campaign was modified by another request...` | the developer-facing fallback |
| `Type` | `Conflict` | the HTTP status, via one mapping table |
| `LocalizationKey` | `CampaignConcurrencyConflict` | the resource key for the user-facing message |
| `MessageArguments` | `[minAmount, maxAmount]` | values for a formatted message such as the amount range |

Errors are declared once per area in `CustomErrors`, never inlined in handlers:

```csharp
public static readonly Error ConcurrencyConflict = new("Campaign.ConcurrencyConflict",
                                                       "The campaign was modified by another request. Reload it and try again.",
                                                       ErrorTypes.Conflict,
                                                       "CampaignConcurrencyConflict");
```

`ResultValue<T>` extends `Result` and adds the value, which throws if you read it from a failure. It also has an
implicit conversion from `TValue`, so a handler can return a DTO where the signature expects a result.

`Result` and `ResultValue<T>` are serialized as-is on success, which gives every successful response the same
envelope:

```json
{
  "isSuccess": true,
  "error": {
    "code": "",
    "description": "",
    "type": null,
    "localizationKey": "",
    "messageArguments": null
  },
  "value": { }
}
```

### Validation

FluentValidation runs as a MediatR pipeline behavior, so no handler is ever called with an invalid request and no
controller contains validation code.

```csharp
public class ValdiationBehavior<TRequest, TResponse>(
        IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest, TResponse>
                 where TRequest : notnull
                 where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request,
                                        RequestHandlerDelegate<TResponse> next,
                                        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);

        var results = await Task.WhenAll(
               validators.Select(op => op.ValidateAsync(context, cancellationToken)));

        var errors = results.
               SelectMany(op => op.Errors)
               .Where(op => op is not null)
               .GroupBy(op => op.PropertyName)
               .ToDictionary(op => op.Key, op => op.Select(op => op.ErrorMessage).Distinct().ToArray());

        if (errors.Count() == 0)
            return await next(cancellationToken);

        return await CreateFailure(new ValidationErrors(errors));
    }
}
```

Two details matter here. Errors are grouped **by property name**, so the response tells a client which field to
fix rather than dumping a list of strings. And the behavior is constrained to `TResponse : Result`, which is what
lets it build the right failure for both `Result` and `ResultValue<T>` without the handler knowing.

Every message is written as a sentence a user could read, and each one also exists as a resource key so it can be
returned in Arabic:

```csharp
RuleFor(request => request.TitleAr)
    .NotEmpty().WithMessage("The Arabic title is required.")
    .MaximumLength(200).WithMessage("The Arabic title must not exceed 200 characters.");

RuleFor(request => request.GoalAmount)
    .GreaterThan(0).WithMessage("The goal amount must be greater than zero.");

RuleFor(request => request.Currency)
    .IsInEnum().WithMessage("The currency is not supported.");
```

Validators are registered once, by assembly scan, including internal types:

```csharp
services.AddValidatorsFromAssemblyContaining<RegisterCommandValidator>(includeInternalTypes: true);

services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssemblyContaining<RegisterHandler>();
    configuration.AddOpenBehavior(typeof(ValdiationBehavior<,>));
});
```

### Business rules

Rules live where they cannot be skipped. Anything that must hold for the entity to be valid is in the entity;
anything that needs the database (uniqueness, existence, ownership) is in the handler; anything that is purely
about the shape of the input is in the validator.

| Rule | Where | Failure |
|---|---|---|
| Campaign goal must be greater than zero | validator and `Money` | `400` validation |
| Campaign end date must be in the future | handler (early, for the code) and `Campaign.SetDetails` | `Campaign.EndDateInPast` |
| Goal cannot drop below the amount already raised | handler and `Campaign.SetDetails` | `Campaign.GoalBelowRaised` |
| A campaign in a final state cannot be edited | `Campaign.IsFinalState` | `Campaign.NotActive` |
| Arabic and English titles must be unique | handler, excluding itself on update | `Campaign.Conflict` |
| A campaign with donations cannot be deleted | handler counts donations | `Campaign.CannotBeDeleted` |
| Only an active campaign that has not passed its end date accepts donations | `CreateDonationHandler` | `Campaign.NotActive` |
| Donation amount must be within the configured range | validator, handler, `Donation` constructor, DB check constraint | `Donation.AmountOutOfRange` (`422`) |
| Only a pending donation can be marked succeeded | `Donation.MarkSucceeded` | `Donation.InvalidState` |
| A donation needs a receipt number and a completion time | `Donation.MarkSucceeded` | `ArgumentException` |
| Category names and descriptions are required | `Guard.Text` in the entity | `ArgumentException` |
| A category with campaigns cannot be deleted or deactivated | handler counts campaigns | `Category.HasCampaigns`, `Category.CannotBeDeactivated` |
| Email and username are unique, roles must exist | Identity plus explicit checks | `User.Conflict`, `Role.NotFound` |
| Text is trimmed before it is stored or compared | handlers, then `Guard.Text` | n/a |

The campaign lifecycle is enforced by the entity rather than by a status setter anyone can call:

```csharp
public void RecordDonation(decimal amount)
{
    if (amount <= 0)
        throw new ArgumentOutOfRangeException(nameof(amount), amount, "Donation amount must be greater than 0.");

    RaisedAmount += amount;

    if (!IsFinalState && RaisedAmount >= GoalAmount.Amount)
        ChangeStatus(CampaignStatus.Completed);
}
```

`Active` is the only status a campaign starts in, and reaching the goal moves it to `Completed` in the same
transaction as the donation. `Expired` is defined as the terminal state for a campaign that ran out of time, but
nothing sets it on a schedule yet; donations are refused after `EndDate` by the check in `CreateDonationHandler`,
and the scheduler is on the [roadmap](#roadmap). The validator also refuses an end date in the past before the
request reaches the domain, so the client gets the error code rather than an `ArgumentException`.

### The list contract

Every list endpoint returns the same envelope, built in one place:

```csharp
public static PaginatedResult<T> Create(IEnumerable<T> items,
                                        int totalCount,
                                        int page,
                                        int pageSize,
                                        string? message = null)
    => new()
    {
        Message = message,
        Items = items,
        Pagination = new PaginationMetadata
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = pageSize > 0
                         ? (int)System.Math.Ceiling(totalCount / (double)pageSize)
                         : 0
        },
    };
```

```json
{
  "message": "Campaigns retrieved successfully.",
  "isSuccess": true,
  "items": [],
  "pagination": {
    "page": 1,
    "pageSize": 10,
    "totalCount": 42,
    "totalPages": 5,
    "hasNextPage": true,
    "hasPreviousPage": false
  }
}
```

**Pagination.** `page` defaults to 1 and `pageSize` to 10, capped at 100. The count is taken before `Skip`/`Take`,
so `totalCount` is the size of the filtered set, not the page. Handlers reject bad paging themselves as well as in
the validator, returning `IsSuccess = false` with the localized `InvalidPagination` message and a `400`.

**Filtering.** Only the admin donation list filters, because it is the only endpoint where an operator needs to
narrow a set:

| Parameter | Matches |
|---|---|
| `status` | `Donation.Status`, validated against the enum |
| `campaignId` | `Donation.CampaignId` |
| `donorId` | `Donation.CreatedByUserId` |
| `from`, `to` | `Donation.CreatedAt` range, rejected if `from > to` |

The filters are composed into a single expression that is only applied when a value is present, so an absent
filter costs nothing:

```csharp
Expression<Func<DonationEntity, bool>> predicate = donation =>
    (status == null || donation.Status == status)
    && (campaignId == null || donation.CampaignId == campaignId)
    && (donorId == null || donation.CreatedByUserId == donorId)
    && (from == null || donation.CreatedAt >= from)
    && (to == null || donation.CreatedAt <= to);
```

**Sorting.** Each list has one documented order, chosen in the handler by property name so the column is a real
column and not a client-supplied string:

| Endpoint | Order |
|---|---|
| `GET /campaigns`, `/campaigns/mine`, `/campaigns/success-stories` | `CreatedAt` descending |
| `GET /categories` | `NameEn` ascending |
| `GET /donations/mine`, `GET /admin/donations` | `CreatedAt` descending |

**Searching.** `searchTerm` is accepted by the campaign lists and the category list. It is applied over every
`string` property of the entity, built as an expression tree so the filter is translated to SQL rather than
evaluated in memory:

```csharp
foreach (var prop in typeof(TEntity).GetProperties())
{
    if (prop.PropertyType == typeof(string))
    {
        MemberExpression member = Expression.Property(parameter, prop);

        MethodCallExpression contains =
         Expression.Call(member, typeof(string).GetMethod("Contains",
                              new[] { typeof(string) })!,
                              Expression.Constant(searchTerm));

        searchExpr = searchExpr == null ? contains : Expression.OrElse(searchExpr, contains);
    }
}
```

That means a campaign search covers both titles, both descriptions and the banner name, and a category search
covers both names and both descriptions. Matching follows the SQL Server collation, which is case-insensitive by
default. The term is limited to 200 characters by the validator.

**Projection.** Lists never materialize entities. A single `Expression<Func<Campaign, CampaignResponseDTO>>` is
shared by the public list, the mine list, the success stories and the by-id query, so the shape cannot drift
between them. Values that need the clock (`ProgressPercent`, `DaysLeft`) are computed after materialization by
`WithMetrics(utcNow)`, because they cannot be translated to SQL.

### Error handling and ProblemDetails

Three paths produce an error response, and all three end in `application/problem+json` with the same shape.

1. **A failed `Result`** from a handler is converted by `ResultErrorHandler`, which the controllers call
   explicitly. This is deliberate: the controller decides between a `Result` and a problem response, so the happy
   path stays a normal `Ok(result)`.
2. **An unexpected exception** is caught by `GlobalExceptionHandler` (`IExceptionHandler`), which logs it with a
   trace id and returns `500`.
3. **A concurrency exception** that escaped a handler is also caught there and mapped to `409`, because a lost
   `rowversion` race is a client conflict, not a server fault.

The status comes from one table:

| `ErrorTypes` | HTTP |
|---|---|
| `Validation`, `BadRequest`, `Failure` | `400` |
| `Unauthorized` | `401` |
| `Forbidden` | `403` |
| `NotFound` | `404` |
| `Conflict` | `409` |
| `UnProcessableEntity` | `422` |
| anything else | `500` |

A failure looks like this:

```json
{
  "type": null,
  "title": "Conflict",
  "status": 409,
  "detail": "The campaign was modified by another request. Reload it and try again.",
  "instance": "/api/v1/campaigns/3f0a...",
  "code": "Campaign.ConcurrencyConflict",
  "traceId": "00-9f1c...-01"
}
```

`title` is the localized name of the error type, `detail` is the localized message for the error's
`LocalizationKey`, and `code` and `traceId` are added as extensions. The trace id is the current `Activity` id
when there is one, so a client report can be matched to a log line.

Validation failures use the standard `ValidationProblemDetails` shape, with one entry per property:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/v1/campaigns",
  "code": "Validation.Failed",
  "traceId": "00-9f1c...-01",
  "errors": {
    "RequestDTO.TitleAr": ["The Arabic title is required."],
    "RequestDTO.GoalAmount": ["The goal amount must be greater than zero."]
  }
}
```

The error codes a client can rely on:

| Code | Status |
|---|---|
| `Campaign.NotFound` | 404 |
| `Campaign.Conflict` | 409 |
| `Campaign.ConcurrencyConflict` | 409 |
| `Campaign.EndDateInPast` | 400 |
| `Campaign.GoalBelowRaised` | 400 |
| `Campaign.NotActive` | 409 |
| `Category.NotFound` | 404 |
| `Category.Conflict` | 409 |
| `Category.HasCampaigns` | 409 |
| `Donation.NotFound` | 404 |
| `Donation.InvalidState` | 409 |
| `Donation.AmountOutOfRange` | 422 |
| `User.Unauthorized`, `Token.Unauthorized` | 401 |
| `User.Forbidden` | 403 |
| `User.Conflict` | 409 |
| `Validation.Failed` | 400 |

## Endpoints

All routes are versioned in the URL and live under `/api/v1`. The version is mandatory
(`AssumeDefaultVersionWhenUnspecified = false`), so `/api/v1/...` is the only form that resolves.

### Authentication

| Method | Route | Access | Rate limit | Returns |
|---|---|---|---|---|
| `POST` | `/api/v1/auth/register` | anonymous | `auth` | `200` with `RegisterResponseDTO` |
| `POST` | `/api/v1/auth/login` | anonymous | `auth` | `200` with `LoginResponseDTO` |
| `POST` | `/api/v1/auth/refresh-token` | anonymous | `auth` | `200` with the rotated refresh token |
| `POST` | `/api/v1/auth/logout` | any authenticated user | global | `200` |
| `GET` | `/api/v1/auth/me` | any authenticated user | global | `200` with `UserProfileResponseDTO` |
| `POST` | `/api/v1/auth/create-admin-or-staff` | `Admin` | global | `201` with `CreateAdminOrStaffResponseDTO` |

### Campaigns

| Method | Route | Access | Returns |
|---|---|---|---|
| `POST` | `/api/v1/campaigns` | `Admin` | `201` with `Location` header and `CampaignResponseDTO` |
| `PUT` | `/api/v1/campaigns/{id}` | `Admin` + `CampaignOwner` | `200` with `CampaignResponseDTO` |
| `DELETE` | `/api/v1/campaigns/{id}` | `Admin` + `CampaignOwner` | `204` |
| `GET` | `/api/v1/campaigns` | anonymous | `200` with a page of active campaigns |
| `GET` | `/api/v1/campaigns/{id}` | anonymous | `200` with one campaign |
| `GET` | `/api/v1/campaigns/mine` | `Admin`, `CampaignManager` | `200` with a page of the caller's campaigns |
| `GET` | `/api/v1/campaigns/success-stories` | anonymous | `200` with a page of completed campaigns |

Query parameters for the campaign lists: `page`, `pageSize`, `searchTerm`. All three list endpoints return
`PaginatedResult<CampaignLocalizedResponseDTO>`, and every response follows `Accept-Language`.

### Categories

| Method | Route | Access | Returns |
|---|---|---|---|
| `POST` | `/api/v1/categories` | `Admin` | `201` with `CategoryResponseDTO` |
| `PUT` | `/api/v1/categories/{id}` | `Admin` | `200` with `CategoryResponseDTO` |
| `DELETE` | `/api/v1/categories/{id}` | `Admin` | `200` with the deleted id |
| `GET` | `/api/v1/categories` | anonymous | `200` with a page of categories |
| `GET` | `/api/v1/categories/{id}` | anonymous | `200` with one category |

`GET /api/v1/categories` accepts `page`, `pageSize` and `searchTerm`, and is ordered by `NameEn`.

### Donations

| Method | Route | Access | Rate limit | Returns |
|---|---|---|---|---|
| `POST` | `/api/v1/campaigns/{campaignId}/donations` | any authenticated user | `donations` | `201` with `DonationResponseDTO` |
| `GET` | `/api/v1/donations/mine` | any authenticated user | `donations` | `200` with a page of the caller's donations |
| `GET` | `/api/v1/donations/{id}` | the donor, or `Admin` | `donations` | `200` with `DonationResponseDTO` |
| `GET` | `/api/v1/admin/donations` | `Admin` | `donations` | `200` with a page of all donations |
| `POST` | `/api/v1/admin/donations/{id}/mark-succeeded` | `Admin` | `donations` | `200` with `DonationResponseDTO` |

`GET /api/v1/admin/donations` accepts `page`, `pageSize`, `status`, `campaignId`, `donorId`, `from` and `to`.

## Request and response examples

Every example below is the actual payload shape from the DTOs. Successful bodies are wrapped in the
`Result`/`ResultValue` envelope shown earlier; only `value` is reproduced here to keep the examples readable.

### Register

```http
POST /api/v1/auth/register
Content-Type: application/json
Accept-Language: ar-EG
```

```json
{
  "userName": "ahmed_donor",
  "fullName": "Ahmed Mohamed",
  "email": "donor@example.com",
  "password": "Passw0rd",
  "confirmPassword": "Passw0rd",
  "preferredLanguage": "ar"
}
```

```json
{
  "userName": "ahmed_donor",
  "fullName": "Ahmed Mohamed",
  "email": "donor@example.com",
  "accessToken": "eyJhbGciOiJIUzI1NiIs..."
}
```

Registration always assigns the `Donor` role and returns an access token, so a new donor does not have to log in
again. If the role is missing, the account is deleted again before the error is returned.

### Login and refresh

```http
POST /api/v1/auth/login
Content-Type: application/json
```

```json
{ "email": "donor@example.com", "password": "Passw0rd" }
```

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "8f14e45f-ea4b-4c1d-9d0e-2f9d8a7c1b32.eyJhbGciOiJIUzI1NiIs..."
}
```

The refresh token is `"{id}.{rawToken}"`. Send it back unchanged:

```http
POST /api/v1/auth/refresh-token
Content-Type: application/json
```

```json
{ "refreshToken": "8f14e45f-ea4b-4c1d-9d0e-2f9d8a7c1b32.eyJhbGciOiJIUzI1NiIs..." }
```

```json
{ "refreshToken": "c1f9a2b7-11d4-4f6e-8a3c-5b2e9d7f4a10.eyJhbGciOiJIUzI1NiIs..." }
```

The old token is revoked in the same call. Presenting it again fails with `401` and `Token.Unauthorized`.

### Create a campaign

```http
POST /api/v1/campaigns
Authorization: Bearer <admin access token>
Content-Type: application/json
```

```json
{
  "titleAr": "كسوة الشتاء",
  "titleEn": "Winter clothing",
  "descriptionAr": "حملة لتوفير ملابس الشتاء للأسر الأكثر احتياجًا.",
  "descriptionEn": "A campaign to provide winter clothes for families in need.",
  "bannerName": "winter-2026.png",
  "goalAmount": 50000,
  "currency": "EGP",
  "endDate": "2027-02-28T00:00:00Z",
  "categoryId": "7d3f1c2a-8b64-4e19-9a05-6f2c8d1b4e77"
}
```

```json
{
  "id": "3f0a1b2c-4d5e-4f60-8a71-9b2c3d4e5f60",
  "titleAr": "كسوة الشتاء",
  "titleEn": "Winter clothing",
  "descriptionAr": "حملة لتوفير ملابس الشتاء للأسر الأكثر احتياجًا.",
  "descriptionEn": "A campaign to provide winter clothes for families in need.",
  "bannerName": "winter-2026.png",
  "goalAmount": 50000,
  "currency": "EGP",
  "raisedAmount": 0,
  "progressPercent": 0,
  "daysLeft": 79,
  "endDate": "2027-02-28T00:00:00Z",
  "status": "Active",
  "categoryId": "7d3f1c2a-8b64-4e19-9a05-6f2c8d1b4e77",
  "categoryNameAr": "ملابس",
  "categoryNameEn": "Clothing",
  "createdAt": "2026-12-11T21:04:11.482+00:00",
  "rowVersion": "AAAAAAAAB9E="
}
```

`status` and `currency` are enum names, not numbers, because the API registers `JsonStringEnumConverter`.
`rowVersion` is the base64 value the client must send back on update.

### Read one campaign in Arabic

```http
GET /api/v1/campaigns/3f0a1b2c-4d5e-4f60-8a71-9b2c3d4e5f60
Accept-Language: ar-EG
```

```json
{
  "id": "3f0a1b2c-4d5e-4f60-8a71-9b2c3d4e5f60",
  "title": "كسوة الشتاء",
  "description": "حملة لتوفير ملابس الشتاء للأسر الأكثر احتياجًا.",
  "bannerName": "winter-2026.png",
  "goalAmount": 50000,
  "currency": "EGP",
  "raisedAmount": 12500,
  "progressPercent": 25,
  "daysLeft": 79,
  "endDate": "2027-02-28T00:00:00Z",
  "status": "Active",
  "categoryId": "7d3f1c2a-8b64-4e19-9a05-6f2c8d1b4e77",
  "categoryName": "ملابس",
  "createdAt": "2026-12-11T21:04:11.482+00:00",
  "rowVersion": "AAAAAAAAB9E="
}
```

The public shape is the localized one: one `title`, one `description`, one `categoryName`, chosen by
`Accept-Language`. The admin shape keeps both languages so the editor can show them side by side.

### List campaigns

```http
GET /api/v1/campaigns?page=1&pageSize=10&searchTerm=winter
Accept-Language: en
```

```json
{
  "message": "Campaigns retrieved successfully.",
  "isSuccess": true,
  "items": [
    {
      "id": "3f0a1b2c-4d5e-4f60-8a71-9b2c3d4e5f60",
      "title": "Winter clothing",
      "description": "A campaign to provide winter clothes for families in need.",
      "bannerName": "winter-2026.png",
      "goalAmount": 50000,
      "currency": "EGP",
      "raisedAmount": 12500,
      "progressPercent": 25,
      "daysLeft": 79,
      "endDate": "2027-02-28T00:00:00Z",
      "status": "Active",
      "categoryId": "7d3f1c2a-8b64-4e19-9a05-6f2c8d1b4e77",
      "categoryName": "Clothing",
      "createdAt": "2026-12-11T21:04:11.482+00:00",
      "rowVersion": "AAAAAAAAB9E="
    }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 10,
    "totalCount": 1,
    "totalPages": 1,
    "hasNextPage": false,
    "hasPreviousPage": false
  }
}
```

### Donate

```http
POST /api/v1/campaigns/3f0a1b2c-4d5e-4f60-8a71-9b2c3d4e5f60/donations
Authorization: Bearer <donor access token>
Content-Type: application/json
```

```json
{ "amount": 250 }
```

```json
{
  "id": "b21c3d4e-5f60-4a71-8b82-9c3d4e5f6071",
  "campaignId": "3f0a1b2c-4d5e-4f60-8a71-9b2c3d4e5f60",
  "campaignTitle": "Winter clothing",
  "campaignTitleAr": "كسوة الشتاء",
  "campaignTitleEn": "Winter clothing",
  "amount": 250,
  "currency": "EGP",
  "status": "Pending",
  "createdAt": "2026-12-11T21:20:03.117+00:00",
  "completeAt": null,
  "receiptNumber": null
}
```

The currency is taken from the campaign, not from the request: a donation is always in the currency of the
campaign it belongs to.

### Confirm a donation

```http
POST /api/v1/admin/donations/b21c3d4e-5f60-4a71-8b82-9c3d4e5f6071/mark-succeeded
Authorization: Bearer <admin access token>
```

```json
{
  "id": "b21c3d4e-5f60-4a71-8b82-9c3d4e5f6071",
  "campaignId": "3f0a1b2c-4d5e-4f60-8a71-9b2c3d4e5f60",
  "campaignTitle": "Winter clothing",
  "campaignTitleAr": "كسوة الشتاء",
  "campaignTitleEn": "Winter clothing",
  "amount": 250,
  "currency": "EGP",
  "status": "Succeeded",
  "createdAt": "2026-12-11T21:20:03.117+00:00",
  "completeAt": "2026-12-11T21:24:40.902",
  "receiptNumber": "DN-2026-000001"
}
```

The receipt number comes from a SQL Server sequence (`DonationReceiptSequence`), formatted as
`DN-{year}-{sequence:D6}`, so it is unique without a lock on the donations table. Confirming a donation also
raises the campaign's `RaisedAmount`, and the campaign moves to `Completed` if the goal is reached.

## Caching

Caching sits behind one interface, so a handler does not know whether it is talking to memory or Redis:

```csharp
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
```

`Cache:Provider` selects the implementation at startup: `Memory` uses `IMemoryCache`, `Redis` uses
`IDistributedCache` with the configured instance name. Anything else throws, so a typo cannot silently fall back
to an in-process cache in production. Entries expire 10 minutes absolute and 2 minutes sliding, both configurable,
and the options are validated at startup (`sliding` may not exceed `absolute`).

The keys are namespaced by concern, and every list key carries a **version segment**:

| Key | Contents |
|---|---|
| `campaigns:list:version` | current version token for the public campaign list |
| `campaigns:list:{version}:{page}:{pageSize}:{language}:{searchHash}` | one page of the public list |
| `campaigns:mine:{ownerId:N}:version` | current version token for one owner's list |
| `campaigns:mine:{ownerId:N}:{version}:{page}:{pageSize}:{language}:{searchHash}` | one page of that owner's list |
| `campaigns:detail:{id:N}:{language}` | one campaign, per language |
| `donations:mine:{donorId:N}:version` | current version token for one donor's list |
| `donations:mine:{donorId:N}:{version}:{page}:{pageSize}:{language}` | one page of that donor's list |

Two details make this work in practice:

- **The search term is hashed, not embedded.** It is trimmed, upper-cased, hashed with SHA-256 and stored as hex,
  so the key length is fixed and two searches that differ only by case share a cache entry.
- **Invalidation bumps the version instead of enumerating keys.** There is no way to delete
  `campaigns:list:*` through `IDistributedCache`, so `CampaignCacheInvalidator` deletes the version token; the next
  read mints a new one and every older page becomes unreachable and expires on its own.

```csharp
public async Task InvalidateCampaignAsync(Guid? campaignId, Guid? ownerId, CancellationToken cancellationToken = default)
{
    await cache.RemoveAsync(CampaignCacheKeys.ListVersion, cancellationToken);
    if (ownerId is Guid owner)
        await cache.RemoveAsync(CampaignCacheKeys.MineListVersion(owner), cancellationToken);

    if (campaignId is Guid id)
    {
        await cache.RemoveAsync(CampaignCacheKeys.Detail(id, "ar"), cancellationToken);
        await cache.RemoveAsync(CampaignCacheKeys.Detail(id, "en"), cancellationToken);
    }
}
```

Create, update and delete of a campaign invalidate all three; creating a donation or confirming one invalidates
the donor's list, and confirming one also invalidates the campaign (because `RaisedAmount` changed). Reads that are
not cached today are the admin donation list, the category lists and the success stories, since they are operator
or low-traffic views.

## Localization

Responses exist in English and Arabic. There are two mechanisms, and the difference is intentional.

**Framework messages** (list messages, error titles, error details, validation messages) go through
`IStringLocalizer<SharedResource>`, wrapped in `IAppLocalizer` so the Application layer depends on one small
interface rather than on ASP.NET Core localization:

```csharp
public string Get(string key, params object[] arguments)
{
    return _localizer[key, arguments].Value;
}
```

The resource files live in `DonationHub.Application/Resources/Localization`:

| File | Culture | Contents |
|---|---|---|
| `SharedResource.resx` | neutral (English) | every key |
| `SharedResource.ar.resx` | `ar` | the same keys in Arabic |
| `SharedResource.ar-EG.resx` | `ar-EG` | empty, so lookups fall back to `ar` |

Request cultures are `en-US` and `ar-EG`; UI cultures are `en` and `ar`; the default is `en-US`. The only provider
is `AcceptLanguageHeaderRequestCultureProvider`, so the language comes from the `Accept-Language` header and
nothing else:

```csharp
var options = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en-US"),
    SupportedCultures = cultures,
    SupportedUICultures = uiCultures,

    RequestCultureProviders = [
        new AcceptLanguageHeaderRequestCultureProvider()
        ]
};
```

Validation messages are keys as well as text. The English sentence is what the validator carries, and the same
string is a key in both resx files, so the message a client sees is translated without the validator knowing
anything about cultures.

**Bilingual content** (campaign and category text) cannot come from the framework, because both languages are
stored in the same row. Those DTOs choose a field explicitly:

```csharp
public static bool IsArabic(string? acceptLanguage)
{
    if (string.IsNullOrWhiteSpace(acceptLanguage))
        return false;

    var first = acceptLanguage.Split(',')[0].Split(';')[0].Trim();

    return first.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
}
```

So `ar`, `ar-EG`, `ar-SA` and `ar;q=0.9` all select Arabic, and anything else falls back to English. The chosen
language is part of the cache key, which is why a campaign is cached once per language rather than once per
request.

## Configuration

Settings are bound to strongly typed classes and validated at startup, so a broken configuration fails on boot
instead of on the first request that needs it.

| Section | Class | Keys | Validation |
|---|---|---|---|
| `JwtSettings` | `JWTSettings` | `SecretKEY`, `ExpiryMinutes`, `RefreshTokenExpiryDays`, `Issuer`, `Audience` | `ValidateDataAnnotations` + `ValidateOnStart` |
| `DonationOptions` | `DonationOptions` | `MinAmount`, `MaxAmount` | `MinAmount > 0` and `MaxAmount >= MinAmount` |
| `Cache` | `CacheOptions` | `Provider`, `RedisConnection`, `InstanceName`, `AbsoluteExpirationMinutes`, `SlidingExpirationMinutes` | positive expirations, sliding <= absolute, provider must be known |
| `Cors` | `CorsOptions` | `AllowedOrigins`, `AllowedMethods`, `AllowedHeaders` | explicit origins only, no wildcards, unique values |
| `RateLimiting` | `RateLimitingOptions` | `Global`, `Auth`, `Donations` each with `PermitLimit`, `WindowSeconds`, `QueueLimit`, `AutoReplenishment` | positive limits and windows |
| `Seed:Admin` | read directly | `UserName`, `FullName`, `Email`, `PhoneNumber`, `PreferredLanguage`, `Role`, `EmailConfirmed`, `PhoneNumberConfirmed`, `Password` | password must be supplied, or seeding fails with the command to set it |
| `Identity:Roles` | read directly | `Id`, `Name` per role | role id and name are required |

Rate limiting uses fixed windows and returns `429` with a `Retry-After` header and a `ProblemDetails` body:

| Policy | Partition | Default |
|---|---|---|
| global | one partition for the whole app | 100 requests / 60 s |
| `auth` | client IP | 10 requests / 60 s |
| `donations` | user id from the token, falling back to IP | 20 requests / 60 s |

CORS is a named policy (`DonationHubFrontend`) built from configuration. Origins must be absolute `http`/`https`
origins with no path, and methods and headers must be explicit tokens, which rules out `*` by construction.

Secrets are not in the repository. The API project has a `UserSecretsId`, and these are read from user secrets in
development:

```bash
dotnet user-secrets set "JwtSettings:SecretKEY" "<32+ character signing key>" --project ./DonationHub
dotnet user-secrets set "Seed:Admin:Password" "<admin password>" --project ./DonationHub
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>" --project ./DonationHub
```

In other environments the same keys come from environment variables or the host's secret store.

## Donations and payments

What runs today is a two-step flow, and it is honest about being a placeholder for a gateway:

1. `POST /api/v1/campaigns/{campaignId}/donations` creates a `Donation` in `Pending`, in the campaign's currency.
2. `POST /api/v1/admin/donations/{id}/mark-succeeded` confirms it: the donation moves to `Succeeded` with a
   receipt number and a completion time, and the campaign's raised amount goes up.

Nothing charges a card yet. The pieces for a Stripe checkout are modelled but not wired:

| Piece | State |
|---|---|
| `PaymentAttempt` (checkout session id, payment intent id, amount, status, failure code) | entity, EF configuration and factory method exist |
| `PaymentAttemptStatus` (`Created`, `Succeeded`, `Failed`, `Expired`) | defined |
| `ProcessedStripeEvent` (event id as primary key, type, processed at) | entity and configuration exist, ready for webhook de-duplication |
| `IdempotencyRecord` (user id + request hash unique, stored response body and status code) | entity and configuration exist, no middleware reads it yet |
| Stripe SDK, webhook endpoint, checkout session creation | not implemented |

The intended shape, when it is built, is the one the schema already implies: create the donation, open a checkout
session and record a `PaymentAttempt`; on webhook, insert the event id into `ProcessedStripeEvents` so a redelivery
is ignored, then run the same confirmation path the admin endpoint uses today. Keeping confirmation in one place
means the campaign total can only move one way per donation.

## Running locally

Prerequisites:

- .NET SDK 10.0.114 or a later 10.0.x patch (`global.json` pins the version with `rollForward: latestPatch`)
- SQL Server (LocalDB, Developer edition or a container)
- Redis, only if you set `Cache:Provider` to `Redis`
- `dotnet-ef` for migrations: `dotnet tool install --global dotnet-ef`

```bash
git clone https://github.com/AHMED1523452/DonationHub.git
cd DonationHub
```

Set the secrets listed in [Configuration](#configuration), then create the database:

```bash
dotnet ef database update \
  --project ./DonationHub.Infrastructure \
  --startup-project ./DonationHub
```

Run it:

```bash
dotnet run --project ./DonationHub
```

`launchSettings.json` exposes two profiles: `http` on `http://localhost:5141` and `https` on
`https://localhost:7131` (with HTTP on 5141 alongside). HTTPS redirection is enabled, so use the `https` profile
when testing a browser client.

In Development the API serves:

| UI | Route |
|---|---|
| Swagger UI, one document per API version | `/swagger` |
| Scalar, reading `/swagger/v1/swagger.json` | `/scalar/v1` |

Both are registered only in Development. Swagger carries a Bearer security definition, so a token can be pasted
straight into the authorize box.

On first start `DatabaseSeeder` creates the admin account from `Seed:Admin` if it is missing, and the three roles
are already in the model as seed data, so the database is usable without manual inserts.

## Tests

Two test projects, both xUnit, with coverlet collectors wired in.

| Project | References | Style | Covers |
|---|---|---|---|
| `DonationHub.Domain.Tests` | `DonationHub.Domain` | no mocks | `Campaign` (goal, end date, final-state update, reaching the goal), `Category` (blank text), `Donation` (amount bounds including the exact boundaries, double `MarkSucceeded`), `Money` (positive and non-positive amounts), `ValueObject` equality, `SoftDeletable`, and the supporting records (`PaymentAttempt`, refresh token expiry) |
| `DonationHub.Applications.Tests` | `DonationHub.Application`, `DonationHub.Infrastructure` | fakes in `TestSupport` plus Moq | handlers, validators and the validation behavior |

`TestSupport` holds the fakes that keep handler tests database-free: `FakeRepository`, `FakeUnitOfWork`,
`FakeCurrentUserService`, `FakeCampaignCacheInvalidator`, `FakeDonationCacheInvalidator`, `FixedTimeProvider` and
`TestData`.

What the application tests actually assert:

- `ValidationBehaviorTests` - an invalid request returns `Validation.Failed` and the handler is never called.
- `CreateCampaignHandlerTests` - a valid command adds and saves once, padded text is stored trimmed, an unknown
  category returns `Category.NotFound` without saving.
- `UpdateCampaignHandlerTests` - unknown id, a goal below the raised amount, and a `DbUpdateConcurrencyException`
  on save all return the right error.
- `DeleteCampaignHandlerTests` - a campaign with donations cannot be deleted.
- `CreateCampaignCommandValidatorTests` - a complete payload passes, a non-positive goal fails on the goal field.
- `CampaignMetricsTests` - progress is capped at 100, and days left is 0 once the end date has passed.
- `CreateDonationHandlerTests` - an active campaign gets a pending donation, amounts outside the configured range
  return `Donation.AmountOutOfRange`, an inactive or expired campaign returns `Campaign.NotActive`.
- `GetDonationByIdHandlerTests` - the donor sees the donation, another user gets `Donation.NotFound`.
- `MarkDonationSucceededHandlerTests` - a pending donation succeeds and raises the campaign, a non-pending one
  returns `Donation.InvalidState`, a concurrency exception is retried and succeeds, and exhausting the retries
  returns `Campaign.ConcurrencyConflict`.
- `CategoryHandlerTests` - duplicate names conflict, padded text is trimmed, a category with campaigns cannot be
  deleted.
- `LoginServiceTests` - a wrong password and an unknown email return the same error, so the response cannot be
  used to enumerate accounts.
- `RegisterRequestValidatorTests` - passwords that break the policy are rejected with the matching message.

Run everything:

```bash
dotnet test DonationHub.slnx
```

Or one project:

```bash
dotnet test ./DonationHub.Domain.Tests
dotnet test ./DonationHub.Applications.Tests
```

## Roadmap

- Stripe checkout: create a `PaymentAttempt` with the session id, and confirm the donation from the webhook
  instead of the admin endpoint.
- Webhook ingestion: reject redeliveries through `ProcessedStripeEvents`, and record failures on the attempt.
- Idempotency middleware: honour `IdempotencyRecord` so a retried `POST` returns the stored response instead of
  creating a second donation.
- Expire campaigns automatically once `EndDate` passes, instead of relying on the status check at donation time.
- Email confirmation delivery for newly registered donors.
- Integration tests against a real SQL Server container, for the pieces unit tests cannot reach: query filters,
  the interceptor, `rowversion` and the receipt sequence.

## Placeholders

Values the code deliberately does not contain. Fill them in your environment, never in the repository.

- `Seed:Admin:Password` - the seeded administrator's password (user secret).
- `JwtSettings:SecretKEY` - the JWT signing key (user secret, 32+ characters for HS256).
- `ConnectionStrings:DefaultConnection` - the SQL Server instance and database.
- `Cache:RedisConnection` - the Redis endpoint, when `Cache:Provider` is `Redis`.
- `Cors:AllowedOrigins` - the frontend origins for your environment.

## Author

**Ahmed Mohamed Shaaban**

Backend developer, C# and ASP.NET Core Web API.
