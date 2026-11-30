using Microsoft.EntityFrameworkCore;
using MovieDate.Contracts;
using MovieDate.Data;
using Npgsql;

namespace MovieDate.Services;

public enum WatchedMovieOutcome
{
    Success,

    /// <summary>Rating outside <see cref="WatchedMovie.MinRating"/>–<see cref="WatchedMovie.MaxRating"/>.</summary>
    InvalidRating,

    /// <summary>Unknown movie (add) or movie not on this user's list (update/remove).</summary>
    NotFound,

    /// <summary>The movie is already on this user's list.</summary>
    Duplicate,
}

public sealed record WatchedMovieResult(WatchedMovieOutcome Outcome, WatchedMovieResponse? Value = null)
{
    public static WatchedMovieResult Ok(WatchedMovieResponse? value = null) => new(WatchedMovieOutcome.Success, value);

    public static readonly WatchedMovieResult InvalidRating = new(WatchedMovieOutcome.InvalidRating);
    public static readonly WatchedMovieResult NotFound = new(WatchedMovieOutcome.NotFound);
    public static readonly WatchedMovieResult Duplicate = new(WatchedMovieOutcome.Duplicate);
}

/// <summary>
/// A user's watched movies and their ratings. Every operation is scoped to the given user id
/// (AspNetUsers.Id), so another user's entries are indistinguishable from missing ones. Every successful write
/// stamps a match recompute in its own transaction and enqueues it after the commit (S-06); when the caller
/// already has a transaction open (mark-watched), the write joins it, stamps there and leaves the commit and the
/// enqueue to the caller.
/// </summary>
public sealed class WatchedMoviesService(AppDbContext db, MatchRecomputeTrigger trigger, TimeProvider time)
{
    public static bool IsValidRating(int rating) =>
        rating is >= WatchedMovie.MinRating and <= WatchedMovie.MaxRating;

    /// <summary>The user's watched movies, most recently added or re-rated first.</summary>
    public async Task<IReadOnlyList<WatchedMovieResponse>> ListAsync(string userId, CancellationToken ct = default) =>
        await db.WatchedMovies
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.UpdatedAt)
            .ThenBy(w => w.MovieId)
            .Select(w => new WatchedMovieResponse(
                new MovieResponse(w.Movie.Id, w.Movie.Title, w.Movie.OriginalTitle, w.Movie.Year),
                w.Rating,
                w.UpdatedAt))
            .ToListAsync(ct);

    public async Task<WatchedMovieResult> AddAsync(string userId, int movieId, int rating, CancellationToken ct = default)
    {
        if (!IsValidRating(rating))
        {
            return WatchedMovieResult.InvalidRating;
        }

        var movie = await db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == movieId, ct);
        if (movie is null)
        {
            return WatchedMovieResult.NotFound;
        }

        if (await db.WatchedMovies.AnyAsync(w => w.UserId == userId && w.MovieId == movieId, ct))
        {
            return WatchedMovieResult.Duplicate;
        }

        return await WriteAndStampAsync(userId, async token =>
        {
            var now = time.GetUtcNowMicroseconds();
            var watched = new WatchedMovie
            {
                UserId = userId,
                MovieId = movieId,
                Rating = (short)rating,
                CreatedAt = now,
                UpdatedAt = now,
            };
            db.WatchedMovies.Add(watched);

            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // A concurrent add of the same movie by the same user (e.g. a double submit) lost the race.
                return WatchedMovieResult.Duplicate;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                // The user (or the movie) was deleted between the checks above and the insert — e.g. a deleted
                // account whose cookie is still valid until the next security-stamp check.
                return WatchedMovieResult.NotFound;
            }

            return WatchedMovieResult.Ok(ToResponse(watched, movie));
        }, ct);
    }

    public async Task<WatchedMovieResult> UpdateRatingAsync(string userId, int movieId, int rating, CancellationToken ct = default)
    {
        if (!IsValidRating(rating))
        {
            return WatchedMovieResult.InvalidRating;
        }

        return await WriteAndStampAsync(userId, async token =>
        {
            var watched = await db.WatchedMovies
                .Include(w => w.Movie)
                .FirstOrDefaultAsync(w => w.UserId == userId && w.MovieId == movieId, token);
            if (watched is null)
            {
                return WatchedMovieResult.NotFound;
            }

            watched.Rating = (short)rating;
            watched.UpdatedAt = time.GetUtcNowMicroseconds();
            await db.SaveChangesAsync(token);

            return WatchedMovieResult.Ok(ToResponse(watched, watched.Movie));
        }, ct);
    }

    public Task<WatchedMovieResult> RemoveAsync(string userId, int movieId, CancellationToken ct = default) =>
        WriteAndStampAsync(userId, async token =>
        {
            var deleted = await db.WatchedMovies
                .Where(w => w.UserId == userId && w.MovieId == movieId)
                .ExecuteDeleteAsync(token);

            return deleted == 0 ? WatchedMovieResult.NotFound : WatchedMovieResult.Ok();
        }, ct);

    /// <summary>
    /// Runs <paramref name="write"/> and, on success only, stamps the recompute in the same transaction. Joins the
    /// caller's open transaction (stamp only — the caller commits, rolls back and enqueues); otherwise opens its own
    /// inside the retrying execution strategy, rolls back any error outcome (a failed statement has aborted it
    /// anyway) and enqueues after the commit.
    /// </summary>
    private async Task<WatchedMovieResult> WriteAndStampAsync(string userId,
        Func<CancellationToken, Task<WatchedMovieResult>> write, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null)
        {
            var joined = await write(ct);
            if (joined.Outcome == WatchedMovieOutcome.Success)
            {
                await trigger.StampAsync(userId, ct);
            }

            return joined;
        }

        // A user-initiated transaction must run inside the retrying execution strategy (EnableRetryOnFailure);
        // each attempt is replayed from scratch.
        var strategy = db.Database.CreateExecutionStrategy();
        var result = await strategy.ExecuteAsync(async token =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            try
            {
                var outcome = await write(token);
                if (outcome.Outcome != WatchedMovieOutcome.Success)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    db.ChangeTracker.Clear();
                    return outcome;
                }

                await trigger.StampAsync(userId, token);
                await transaction.CommitAsync(token);
                return outcome;
            }
            catch
            {
                // Drop an entity added by the failed attempt so neither a retry nor a later SaveChanges persists it.
                db.ChangeTracker.Clear();
                throw;
            }
        }, ct);

        if (result.Outcome == WatchedMovieOutcome.Success)
        {
            trigger.Enqueue(userId);
        }

        return result;
    }

    private static WatchedMovieResponse ToResponse(WatchedMovie watched, Movie movie) =>
        new(new MovieResponse(movie.Id, movie.Title, movie.OriginalTitle, movie.Year), watched.Rating, watched.UpdatedAt);
}
