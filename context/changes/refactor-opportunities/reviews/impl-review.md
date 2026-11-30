<!-- IMPL-REVIEW-REPORT -->
# Implementation Review: Match-flow Refactor Opportunities

- **Plan**: `context/changes/refactor-opportunities/plan.md`
- **Scope**: Full plan (CI review on PR #6; the PR implements PR C = Phases 5–6)
- **Date**: 2026-11-30
- **CI run**: https://github.com/sebastiankozub/przeprogramowani-MovieDate/actions/runs/46478215190
- **Verdict**: APPROVED
- **Findings**: 0 critical, 0 warnings, 2 observations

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

## Findings

### F1 — Phases 7–8 are not in this PR

- **Severity**: 👁 OBSERVATION
- **Impact**: 🏃 LOW — expected by the plan's PR split
- **Dimension**: Plan Adherence
- **Location**: context/changes/refactor-opportunities/plan.md:69-72
- **Detail**: The plan splits delivery into PRs A–D. This PR is PR C (Phases 5–6), so the shared pending predicate (Phase 7) and the startup sweep (Phase 8) are intentionally absent. Progress items 6.4 (PR C merged) and 4.5 (local manual check) remain unchecked, which is accurate for now.
- **Fix**: Tick 6.4 after merge; ship Phases 7–8 as PR D.
  - Strength: Matches the plan's rollout.
  - Tradeoff: None.
  - Confidence: HIGH — the PR body states its scope.
  - Blind spot: None.
- **Decision**: PENDING

### F2 — New helper classes are public

- **Severity**: 👁 OBSERVATION
- **Impact**: 🏃 LOW — style only
- **Dimension**: Pattern Consistency
- **Location**: Services/UserRowLockExtensions.cs:6
- **Detail**: `TimeProviderExtensions` and `UserRowLockExtensions` are `public static`, while the `Clock` they replace was `internal`. Public is needed for the test project to call the helper unless `InternalsVisibleTo` is set, so this is defensible and matches the other public services.
- **Fix**: Leave as is, or make both internal with `InternalsVisibleTo` for the tests.
  - Strength: Smaller public surface.
  - Tradeoff: Extra assembly attribute for little gain.
  - Confidence: MEDIUM — depends on the project's preference.
  - Blind spot: Other consumers of the assembly.
- **Decision**: PENDING

## Verification run

- `dotnet build movie-date.csproj`: pass, 0 warnings, 0 errors
- `dotnet format --verify-no-changes`: pass
- `dotnet test tests/MovieDate.Tests`: 153/153 passed
- `grep -rn "Clock.Now()" Services/`: no matches; `Services/Clock.cs` is gone
- Spike result recorded in the plan's Phase 6 block and kept as a test pointed at the production helper

<!-- End of report -->
