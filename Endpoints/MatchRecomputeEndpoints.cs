using MovieDate.Services;

namespace MovieDate.Endpoints;

/// <summary>
/// The background match recompute module (S-06): writes call the trigger, the per-machine queue debounces, the
/// worker runs, and a one-shot recovery sweep re-enqueues DB-pending users at process start. Registration only — the recompute has no routes of its own (<c>POST /api/matches/recompute</c>
/// and <c>GET /api/matches/status</c> live in <see cref="MatchesEndpoints"/>).
/// </summary>
public static class MatchRecomputeEndpoints
{
    public static IServiceCollection AddAppMatchRecompute(this IServiceCollection services)
    {
        services.AddOptions<MatchRecomputeOptions>()
            .BindConfiguration(MatchRecomputeOptions.SectionName)
            .Validate(
                o => o.PollInterval > TimeSpan.Zero && o.QuietPeriod >= TimeSpan.Zero && o.MaxDelay >= TimeSpan.Zero,
                $"{MatchRecomputeOptions.SectionName}: PollInterval must be positive and delays non-negative.")
            .ValidateOnStart();
        services.AddSingleton<MatchRecomputeQueue>();
        services.AddScoped<MatchRecomputeTrigger>();

        // The no-worker test fixture removes this registration by its implementation type.
        services.AddHostedService<MatchRecomputeWorker>();

        // One-shot at process start: re-enqueues users the DB says are pending (queued work lost on restart/deploy).
        services.AddHostedService<MatchRecoverySweep>();
        return services;
    }
}
