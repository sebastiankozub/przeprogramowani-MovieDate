using Microsoft.EntityFrameworkCore;
using MovieDate.Data;

namespace MovieDate.Services;

/// <summary>
/// Called by every write that can change a user's matches (S-06). <see cref="StampAsync"/> stamps
/// <see cref="AppUser.MatchesRequestedAt"/> inside the write's transaction so "pending" is visible on every machine;
/// <see cref="Enqueue"/> queues the debounced background recompute on this one and belongs after the commit.
/// Keyed on AspNetUsers.Id, never on the email.
/// </summary>
public sealed class MatchRecomputeTrigger(AppDbContext db, MatchRecomputeQueue queue)
{
    /// <summary>
    /// Stamps the user's <see cref="AppUser.MatchesRequestedAt"/> inside the caller's open transaction. Takes the
    /// user row lock first (<c>FOR NO KEY UPDATE</c> — the same lock the recompute takes before it captures its
    /// start; never <c>FOR UPDATE</c>, which conflicts with every FK insert's <c>KEY SHARE</c>) and reads the time
    /// only once the lock is held, so a recompute either sees this write or starts after it and leaves the user
    /// pending. Throws when no transaction is open.
    /// </summary>
    public async Task StampAsync(string userId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                $"{nameof(StampAsync)} must run inside the write's transaction; none is open.");
        }

        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "AspNetUsers" WHERE "Id" = {userId} FOR NO KEY UPDATE""", ct);

        // Read after the lock is held, as its own step — never inside the locking statement, never Postgres now().
        var requestedAt = Clock.Now();

        // Plain column update; no ConcurrencyStamp rotation needed for a bookkeeping stamp.
        await db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.MatchesRequestedAt, requestedAt), ct);
    }

    /// <summary>Queues the background recompute on this machine. In memory only — call after the commit.</summary>
    public void Enqueue(string userId) => queue.Enqueue(userId);

    /// <summary>Stamps in a transaction of its own, then enqueues. For writes that already committed.</summary>
    public async Task RequestAsync(string userId, CancellationToken ct = default)
    {
        // Deliberately not cancellable: the write already succeeded, so a client aborting now must not skip the
        // stamp — a missing stamp is the one case the status self-heal cannot detect.
        _ = ct;

        // A user-initiated transaction must run inside the retrying execution strategy (EnableRetryOnFailure).
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(CancellationToken.None);
            await StampAsync(userId, CancellationToken.None);
            await transaction.CommitAsync(CancellationToken.None);
        });

        Enqueue(userId);
    }
}
