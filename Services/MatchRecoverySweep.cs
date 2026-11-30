using Microsoft.EntityFrameworkCore;
using MovieDate.Data;

namespace MovieDate.Services;

/// <summary>
/// Recovery, not a scheduled batch: once per process start, enqueues every user the database says is pending
/// (<see cref="MatchPending.IsPending"/>). The queue is in memory, so a restart or deploy drops queued work, and a
/// job that failed in a previous process leaves its user pending. Without this step such users wait until they
/// write again or open <c>/matches</c>. Runs once off the startup path, never repeats and never recomputes inline:
/// the worker drains the queue as usual. Not started by the <c>--migrate</c> release run, which exits before the
/// host starts.
/// </summary>
public sealed class MatchRecoverySweep(
    MatchRecomputeQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<MatchRecoverySweep> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Return to the host right away so the sweep never delays startup or /health.
        await Task.Yield();

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var pending = await db.Users
                .AsNoTracking()
                .Where(MatchPending.IsPending)
                .Select(u => u.Id)
                .ToListAsync(stoppingToken);

            foreach (var userId in pending)
            {
                queue.Enqueue(userId);
            }

            logger.LogInformation("Match recovery sweep enqueued {Count} pending user(s).", pending.Count);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown before the sweep finished; the users stay pending in the DB for the next start.
        }
        catch (Exception ex)
        {
            // Best effort: a failed sweep must not stop the host. Pending users still heal on their next write
            // or status check.
            logger.LogWarning(ex, "Match recovery sweep failed; pending users will heal on their next request.");
        }
    }
}
