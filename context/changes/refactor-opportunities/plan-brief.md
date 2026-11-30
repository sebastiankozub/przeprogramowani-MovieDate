# Match-flow Refactor Opportunities — Plan Brief

> Full plan: `context/changes/refactor-opportunities/plan.md`
> Research: `context/changes/refactor-opportunities/research.md`

## What & Why

This plan fixes the match-flow technical debt that research ranked as worth fixing:

- **#1:** the one failure that silently loses a user's change: a write whose pending stamp is not atomic with it.
- **#2:** an accidental static clock, which also leaves the 2-machine stamps exposed to clock skew.
- **#3:** a missing restart recovery.

Two cheap guard tests pin designs that are deliberate but fragile. The goal is a recompute flow where every successful write is guaranteed to reach the user's match list.

## Starting Point

Seven endpoint call sites run `MatchRecomputeTrigger` after the write has committed. The trigger stamps `MatchesRequestedAt` in its own autocommit statement. A static `Clock` sits beside an injected `TimeProvider`. Self-heal runs only when the user calls `GET /api/matches/status`.

## Desired End State

- The three write services (watched, watchlist, profile) request recomputes themselves: the stamp commits with the write, and the enqueue happens after commit.
- A recompute waits on the user's row lock, so it can never mark a user computed while missing a write.
- Both pending stamps come from the database clock.
- Every restart enqueues the users left pending.
- No endpoint touches the trigger, and `Clock` is gone.

## Key Decisions Made

| Decision | Choice | Why (1 sentence) | Source |
| --- | --- | --- | --- |
| Scope | Ranked #1 + #2 + #3 | Each group can ship on its own, so the plan can stop after any PR. | Plan |
| #1 shape | C1 + C2 together | C1 alone splits the rule across layers; C2 alone stamps before a possible rollback. | Research |
| Stamp/recompute ordering | `FOR NO KEY UPDATE` row lock: the write locks, then reads the time; the recompute locks, then captures `start` | Without it, the in-transaction stamp lets a recompute overtake an uncommitted write and lose it; `FOR UPDATE` would deadlock against FK `KEY SHARE` locks from the mirror upsert. | Plan (+ plan review F1) |
| Clock | DB `clock_timestamp()` for the 2 pending stamps, spike-gated; `TimeProvider` for everything else | Removes cross-machine skew; `now()` would reintroduce the race. | Plan |
| Recovery (`roadmap.md:171`) | "Heal on next write/view" is not enough; add a startup sweep | Every deploy otherwise leaves users stale, and failed jobs get no retry. | Plan |
| Sweep index | None | No migration; one scan per start is cheap at current scale. | Plan |
| Guards | C7 column guard + C6 one-direction characterization | Both S-sized; C6 feeds test-plan R2. | Plan |
| CI required checks | Out of scope | Owner decision; tests run per phase and per PR instead. | Plan |
| Testing | Characterize first, HTTP-level only, no new seam | Every refactor commit runs under a guard; mocks would miss the transactional behaviour. | Plan |
| Delivery | One PR per group (A guards, B #1, C #2, D #3) | Small diffs, agent PR review per group, easy revert. | Plan |
| C4 retry, C6 gate change, C7 replacement, C8 codegen | Not done | Deliberate designs or poor cost/benefit (see research). | Research |

## Scope

**In scope:** guard tests; characterization tests; `AddAppMatchRecompute()`; stamp/enqueue split; recompute row lock; service-owned triggering; `TimeProvider` migration and `Clock` deletion; DB-clock stamps; shared pending predicate; startup recovery sweep; recording the `roadmap.md:171` answer.

**Out of scope:** CI branch protection, worker retry/backoff, the gate/domain change (DDD notes), replacing the upsert, a generated TS client, indexes or migrations, a trigger interface or seam.

## Architecture / Approach

Write service → strategy transaction → [user write + lock user row + read time + stamp `RequestedAt`] → commit → `Enqueue`. If a transaction is already open (mark-watched), the nested call stamps inside it and only the outer caller enqueues.

The recompute transaction locks the user row first, then captures `start`. So a write is either committed and visible to the recompute, or it waits and gets a later stamp.

At startup, a one-shot sweep runs the shared pending predicate and enqueues the matching users.

## Phases at a Glance

| Phase | What it delivers | Key risk |
| --- | --- | --- |
| 1. Guard tests (PR A) | C7 column guard, C6 one-direction test | Recording today's gate codes correctly |
| 2. Characterization (PR B) | Missing no-trigger and rollback-keeps-stamps tests | Forcing the mark-watched rollback path in a test |
| 3. Module + split + lock (PR B) | `AddAppMatchRecompute()`, `StampAsync`/`Enqueue`, recompute row lock, handshake test | Concurrency test flakiness |
| 4. Service-owned requests (PR B) | 3 services trigger; 7 call sites and `ToTriggeringResult` removed | Nested transaction in mark-watched (stamp once, enqueue once) |
| 5. TimeProvider (PR C) | `Clock` deleted, µs helper | Live debounce tests need real time |
| 6. DB clock (PR C) | `clock_timestamp()` stamps after the lock | Spike fails → fall back to `TimeProvider` |
| 7. Pending predicate (PR D) | One SQL-translatable expression | Translation of the nullable comparison |
| 8. Recovery sweep (PR D) | One-shot startup enqueue, boot test, roadmap answer | Boot test needs a second host over the same container (new test pattern) |

**Prerequisites:** Docker running for Testcontainers. Research verified at `8ccd119`.
**Estimated effort:** about 4 sessions, one per PR. PR B is the largest.

## Open Risks & Assumptions

- The Phase 6 spike may show that reading `clock_timestamp()` through EF is awkward under the retry strategy. The fallback keeps the race fix and only leaves skew.
- Row-lock waits add latency to a user's writes while their own recompute runs. This is assumed acceptable (tens of ms).
- During each rolling deploy (PR B, PR C), the old race or clock skew can recur for a few minutes; it heals on the next write, `/status` call or restart.
- The first PR D deploy enqueues every pending user, including never-computed complete profiles. This is intended.
- Certification checkpoint 2026-12-02: the plan itself is the Architect deliverable, and the PRs can land in any number before that date.

## Success Criteria (Summary)

- A successful write can no longer lose its recompute: not on a crash between statements, not on a rollback, and not in a race with a running recompute.
- After a deploy or restart, pending users are recomputed with no action from them.
- The full Testcontainers suite is green after each of the 8 phases, and each PR merges with green CI.
