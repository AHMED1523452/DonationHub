namespace DonationHub.Configurations;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public RateLimitPolicyOptions Global { get; set; } = new();
    public RateLimitPolicyOptions Auth { get; set; } = new();
    public RateLimitPolicyOptions Donations { get; set; } = new();

    public bool IsValid()
        => IsValidPolicy(Global) && IsValidPolicy(Auth) && IsValidPolicy(Donations);

    private static bool IsValidPolicy(RateLimitPolicyOptions policy)
        => policy.PermitLimit > 0 && policy.WindowSeconds > 0 && policy.QueueLimit >= 0;
}

public sealed class RateLimitPolicyOptions
{
    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; }
    public int QueueLimit { get; set; }
    public bool AutoReplenishment { get; set; }
}
