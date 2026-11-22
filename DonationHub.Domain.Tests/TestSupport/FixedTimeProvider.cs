namespace DonationHub.Domain.Tests.TestSupport;

//. the domain never reads the real clock, so the tests decide what "now" is
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
