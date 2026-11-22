namespace DonationHub.Applications.Tests.TestSupport;

//. the handlers never read the real clock, so the tests decide what "now" is
//. Creating like a fake for the time provider to be tested 
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now; //. due to we used the DateTimeOffset in the entities

    public override DateTimeOffset GetUtcNow() => Now; //. that will be called
}
