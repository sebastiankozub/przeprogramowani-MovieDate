using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace MovieDate.Services;

public static class UserRowLockExtensions
{
    /// <summary>
    /// Takes the user's <c>AspNetUsers</c> row lock and then reads the database clock, as two statements in that
    /// order, inside the caller's open transaction. Both match stamps (<see cref="Data.AppUser.MatchesRequestedAt"/>
    /// and the recompute start behind <see cref="Data.AppUser.MatchesComputedAt"/>) come from here, so the two Fly
    /// machines never compare times from different clocks.
    /// <para>
    /// The lock is <c>FOR NO KEY UPDATE</c>, never <c>FOR UPDATE</c>, which conflicts with the <c>KEY SHARE</c>
    /// every FK insert takes. The time is <c>clock_timestamp()</c> read in its own statement once the lock is held:
    /// never <c>now()</c> (transaction start), and never in the locking statement's projection (evaluated before
    /// the lock wait). Postgres returns UTC at microsecond precision, so the value round-trips unchanged through
    /// a timestamptz column. A missing row locks nothing; the time is still returned.
    /// </para>
    /// </summary>
    public static async Task<DateTimeOffset> LockUserAndReadDbTimeAsync(
        this DatabaseFacade database, string userId, CancellationToken ct)
    {
        await database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "AspNetUsers" WHERE "Id" = {userId} FOR NO KEY UPDATE""", ct);

        return await database
            .SqlQueryRaw<DateTimeOffset>("""SELECT clock_timestamp() AS "Value" """)
            .SingleAsync(ct);
    }
}
