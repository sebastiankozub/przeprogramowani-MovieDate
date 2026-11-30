<!-- IMPL-REVIEW-REPORT -->
# Implementation Review: Match-flow Refactor Opportunities

- **Plan**: `context/changes/refactor-opportunities/plan.md`
- **Scope**: Full plan (CI review on PR #5) — this PR implements Phases 2–4 (PR B); Phases 5–8 are out of this PR by the plan's own PR split
- **Date**: 2026-11-30
- **CI run**: https://github.com/sebastiankozub/przeprogramowani-MovieDate/actions/runs/46470030582
- **Verdict**: APPROVED
- **Findings**: 0 critical, 0 warnings, 3 observations

## Verdicts

| Dimension | Verdict |
|-----------|---------|
| Plan Adherence | PASS |
| Scope Discipline | PASS |
| Safety & Quality | PASS |
| Architecture | PASS |
| Pattern Consistency | PASS |
| Test Coverage | PASS |
| Success Criteria | PASS |

Checks run: `dotnet build movie-date.csproj` (0 warnings), `dotnet format --verify-no-changes` (clean), `dotnet test tests/MovieDate.Tests` (152/152 passed), and the Phase 4 grep over `Endpoints/` (only the `AddAppMatchRecompute` registration matches). Manual items 4.5 and 4.6 are unchecked and pending, not a failure.

## Findings

### F1 — Error outcomes now open and roll back a transaction

- **Severity**: 👁 OBSERVATION
- **Impact**: 🏃 LOW — quick decision, safe to batch
- **Dimension**: Safety & Quality
- **Location**: Services/WatchedMoviesService.cs:165
- **Detail**: Watched and watchlist add/update/remove now run inside a strategy transaction, so 404/409 outcomes cost an extra BEGIN and ROLLBACK round trip. The plan accepts this under Performance Considerations. Noted only because a pure no-op write (remove of a missing entry) previously needed one statement.
- **Fix**: No change needed; revisit only if write latency matters.
- **Decision**: PENDING

### F2 — StampAsync silently stamps nothing for a deleted user

- **Severity**: 👁 OBSERVATION
- **Impact**: 🏃 LOW — quick decision, safe to batch
- **Dimension**: Safety & Quality
- **Location**: Services/MatchRecomputeTrigger.cs:38
- **Detail**: If the `AspNetUsers` row is gone, the lock selects nothing and the `ExecuteUpdate` affects 0 rows with no signal. This is harmless today because the write itself fails its FK check first and returns NotFound, so the stamp is never reached on success.
- **Fix**: Optionally assert the updated-row count is 1 and throw otherwise, so a future caller cannot stamp a missing user unnoticed.
- **Decision**: PENDING

### F3 — Unrelated whitespace change in Program.cs

- **Severity**: 👁 OBSERVATION
- **Impact**: 🏃 LOW — quick decision, safe to batch
- **Dimension**: Scope Discipline
- **Location**: Program.cs:59
- **Detail**: `var forecast =  Enumerable...` loses a double space. It is a formatter-only change in the template weather endpoint and is not in the plan. Benign.
- **Fix**: Leave as is, or move into a separate chore commit.
- **Decision**: PENDING

<!-- End of report -->
