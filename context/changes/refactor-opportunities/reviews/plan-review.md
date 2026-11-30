<!-- PLAN-REVIEW-REPORT -->
# Plan Review: Match-flow Refactor Opportunities

- **Plan**: context/changes/refactor-opportunities/plan.md
- **Mode**: Deep
- **Date**: 2026-11-30
- **Verdict**: REVISE → SOUND after triage (all 6 findings fixed in plan)
- **Findings**: 1 critical, 3 warnings, 2 observations

## Verdicts

| Dimension | Verdict |
|-----------|---------|
| End-State Alignment | PASS |
| Lean Execution | PASS |
| Architectural Fitness | PASS |
| Blind Spots | FAIL → PASS after fixes |
| Plan Completeness | WARNING → PASS after fixes |

## Grounding
- 13 of 13 existing paths found; the 3 new-file paths are expected to be absent.
- 4 of 4 symbols found.
- The brief matches the plan.
- Progress: 31 of 31 rows match the success criteria.

## Findings

### F1 — `FOR UPDATE` on the user row deadlocks two recomputes of a matched pair

- **Severity**: ❌ CRITICAL
- **Impact**: 🏃 LOW — quick decision; fix is obvious and narrowly scoped
- **Dimension**: Blind Spots
- **Location**: Critical Implementation Details; Phase 3 §2–3; Phase 6 §2
- **Detail**:
  - `Matches.UserId` and `Matches.CandidateId` have FKs to `AspNetUsers` (`AppDbContext.cs:102-110`), so the mirror upsert takes `FOR KEY SHARE` on every candidate's user row.
  - `FOR UPDATE` conflicts with `KEY SHARE`.
  - Deadlock: A's recompute holds A and needs B, while B's recompute holds B and needs A.
  - The same conflict makes friend, message and watchlist inserts wait on that user's recompute.
- **Fix**: Use `FOR NO KEY UPDATE` everywhere and explain why in Critical Implementation Details.
- **Decision**: FIXED

### F2 — The mark-watched rollback test cannot be written over HTTP as the plan specifies

- **Severity**: ⚠️ WARNING
- **Impact**: 🏃 LOW — quick decision; fix is obvious and narrowly scoped
- **Dimension**: Plan Completeness
- **Location**: Phase 2 §1–2
- **Detail**: Every in-transaction rollback branch (`WatchlistService.cs:131-151`) needs a concurrent writer. The existing `RemoveWatchlistEntryAfterRatingWrite` interceptor (`WatchlistTests.cs:221-312`) already forces one.
- **Fix**: Cover the HTTP-reachable cases (watchlist-add 409, mark-watched 400) in the error-outcome theory, and write the rollback-keeps-stamps test with the interceptor.
- **Decision**: FIXED

### F3 — The Phase 8 boot test needs a fixture pattern the repo does not have

- **Severity**: ⚠️ WARNING
- **Impact**: 🔎 MEDIUM — real tradeoff; pause to reason through it
- **Dimension**: Plan Completeness
- **Location**: Phase 8 §2
- **Detail**: The fixture starts the host while migrating (`PostgresAppFixture.cs:39-43`). Nothing seeds the database before startup, and no test runs a second host.
- **Fix A ⭐ Recommended**: Seed with raw SQL, then boot a second `WebApplicationFactory<Program>` over the same container.
  - Strength: Proves the real boot path.
  - Tradeoff: New test pattern.
  - Confidence: HIGH.
  - Blind spot: CI startup cost.
- **Fix B**: Call the sweep from DI and assert its hosted registration.
  - Strength: Fast.
  - Tradeoff: Does not prove that it runs at boot.
  - Confidence: HIGH.
  - Blind spot: A wiring bug at startup would slip through.
- **Decision**: FIXED (Fix A)

### F4 — The lock-handshake test has no reliable way to tell "the recompute is blocked"

- **Severity**: ⚠️ WARNING
- **Impact**: 🏃 LOW — quick decision; fix is obvious and narrowly scoped
- **Dimension**: Plan Completeness
- **Location**: Phase 3 §4
- **Detail**: "Must not complete while open" invites a flaky delay-based check, and the test would copy the stamp SQL by hand.
- **Fix**: Poll `pg_stat_activity` for `wait_event_type = 'Lock'`, and call the real `StampAsync` inside a strategy-wrapped transaction from a DI scope.
- **Decision**: FIXED

### F5 — "Every PR is safe to roll out one machine at a time" is not quite true for PR B

- **Severity**: 💬 OBSERVATION
- **Impact**: 🏃 LOW — quick decision; fix is obvious and narrowly scoped
- **Dimension**: Blind Spots
- **Location**: Migration Notes
- **Detail**: Old machines' recomputes take no lock during PR B's rollout. PR C briefly mixes clocks.
- **Fix**: Reword Migration Notes to name the mixed-window race and how it heals.
- **Decision**: FIXED

### F6 — The C6 test can state its expected status codes now

- **Severity**: 💬 OBSERVATION
- **Impact**: 🏃 LOW — quick decision; fix is obvious and narrowly scoped
- **Dimension**: Plan Completeness
- **Location**: Phase 1 §2
- **Detail**: Both gates query `UserId == caller` and return 404 when the row is missing (`FriendsService.cs:98-102`, `ConversationService.cs:37-41`).
- **Fix**: Write the concrete expected codes into Phase 1 §2.
- **Decision**: FIXED
