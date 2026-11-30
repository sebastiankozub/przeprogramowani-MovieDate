namespace MovieDate.Services;

public static class TimeProviderExtensions
{
    /// <summary>
    /// The current UTC time truncated to microseconds. Postgres timestamptz stores microseconds, so the
    /// returned value equals what a later read returns.
    /// </summary>
    public static DateTimeOffset GetUtcNowMicroseconds(this TimeProvider time)
    {
        var now = time.GetUtcNow();
        return now.AddTicks(-(now.Ticks % 10));
    }
}
