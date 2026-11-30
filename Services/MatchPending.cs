using System.Linq.Expressions;
using MovieDate.Data;

namespace MovieDate.Services;

/// <summary>
/// The one definition of "this user's matches are pending", shared by the status endpoint and the startup
/// recovery sweep so the two cannot drift. A user is pending when the profile is complete and either the
/// matches were never computed or a recompute was requested after the last one started.
/// It is an expression, not a method, so EF translates it to SQL.
/// </summary>
public static class MatchPending
{
    public static readonly Expression<Func<AppUser, bool>> IsPending = u =>
        u.CityId != null && u.DisplayName != null
        && (u.MatchesComputedAt == null
            || (u.MatchesRequestedAt != null && u.MatchesRequestedAt > u.MatchesComputedAt));
}
