namespace VinylTracker.Domain.Tests;

/// <summary>A clock that always returns the instant it was given.</summary>
public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}
