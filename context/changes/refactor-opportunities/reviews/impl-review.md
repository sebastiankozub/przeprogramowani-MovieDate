<!-- IMPL-REVIEW-REPORT -->
# Implementation Review: Match-flow Refactor Opportunities

- **Plan**: `context/changes/refactor-opportunities/plan.md`
- **Scope**: Full plan (CI review on PR #8). The PR changes the plan by one line (tick 8.6, merge 73a11d7) and otherwise adds docs only (domain distillation, ACL plan, architect report, certification notes, PRD/roadmap decisions)
- **Date**: 2026-12-05
- **CI run**: https://github.com/sebastiankozub/przeprogramowani-MovieDate/actions/runs/47539438111
- **Verdict**: APPROVED
- **Findings**: 0 critical, 1 warning, 1 observation

## Verdicts

| Dimension | Verdict |
|-----------|---------|
| Plan Adherence | PASS |
| Scope Discipline | PASS |
| Safety & Quality | PASS |
| Architecture | PASS |
| Pattern Consistency | PASS |
| Test Coverage | PASS |
| Success Criteria | WARNING |

## Checks run

- `dotnet build movie-date.csproj`: pass, 0 errors.
- `dotnet test tests/MovieDate.Tests`: pass, 154 passed, 0 failed.
- Checkbox 8.6 claims merge `73a11d7`. That commit exists and is "Merge pull request #7 from sebastiankozub/refactor/pending-predicate", so the claim holds.
- Manual item 8.5 is still unchecked (pending, not a failure).
- No source files changed, so no new behavior needs tests.

## Findings

### F1 — PRD non-goal says recompute endpoint is not in production, but code still exposes it everywhere

- **Severity**: ⚠️ WARNING
- **Impact**: 🔎 MEDIUM — real tradeoff; pause to reason through it
- **Dimension**: Success Criteria
- **Location**: context/foundation/prd.md:104
- **Detail**: The PRD now states `POST /api/matches/recompute` exists for tests and local scripts only (Q-03). The endpoint is mapped unconditionally in `Endpoints/MatchesEndpoints.cs:66` for any authenticated user. The distillation already records this as drift D-08. Until the code change lands, the PRD describes behavior production does not have.
- **Fix**: Gate the route on a non-production environment, or add "(not yet enforced, see D-08)" next to the PRD line until the fix ships.
  - Strength: Keeps the PRD and the code aligned; closes the expensive on-demand recompute exposure.
  - Tradeoff: Gating changes the environment contract. `scripts/seed-test-users.mjs --recompute` targets production by default and would need updating.
  - Confidence: HIGH — the route registration and the PRD line are both visible.
  - Blind spot: Whether the Development-only test host covers all integration tests that call the route.
- **Decision**: PENDING

### F2 — Plan file edited after plan completion for a bookkeeping tick inside a docs PR

- **Severity**: 👁 OBSERVATION
- **Impact**: 🏃 LOW — quick decision; fix is obvious and narrowly scoped
- **Dimension**: Scope Discipline
- **Location**: context/changes/refactor-opportunities/plan.md:616
- **Detail**: The plan's step 8.6 is ticked with `73a11d7`, which is a valid merge. The tick is benign. The plan's change folder now has an impl-review from PR #7 and this one, so plan discovery picked this plan only because of that one-line tick. The PR's real content is unrelated to the plan.
- **Fix**: Optional — add a `Plan:` line to docs-only PR bodies, or accept this review as a record only.
- **Decision**: PENDING

<!-- End of report -->
