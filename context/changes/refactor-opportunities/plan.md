# Match-flow Refactor Opportunities Implementation Plan

## Overview

Implement the three ranked refactor opportunities from `context/changes/refactor-opportunities/research.md`, plus two cheap guard tests:

- **#1 (C1 + C2):** the write services own "a successful write requests a recompute". The pending stamp commits atomically with the user's write; the in-memory enqueue happens after commit. Recompute gets its own DI module.
- **#2 (C5):** the static `Clock` is replaced by the injected `TimeProvider`. The two pending stamps come from one clock, the database's.
- **#3 (C3):** a one-shot startup recovery step enqueues every DB-pending user, using a pending predicate shared with `GetStatusAsync`.
- **Guards:** C7 (Match model vs raw-SQL upsert columns) and C6 (one-direction match rows at the access gates).

Every group is test-first, needs no schema change, and ships as its own PR.

## Current State Analysis

- The trigger stamps `MatchesRequestedAt` in a separate autocommit `ExecuteUpdate` *after* the write has committed, then enqueues (`Services/MatchRecomputeTrigger.cs:19-23`). A crash or failure between the two loses the stamp. The code says that is the one case self-heal cannot detect (`:15-17`).
- The trigger is called from 7 endpoint sites (`Endpoints/WatchedMoviesEndpoints.cs:51,73,93`, `Endpoints/WatchlistEndpoints.cs:52,83,102`, `Endpoints/ProfileEndpoints.cs:68`). It is also a parameter of 9 endpoint-file functions: 8 route lambdas plus `ToTriggeringResult` (`ProfileEndpoints.cs:63`).
- Recompute DI (options, `TimeProvider`, queue, trigger, worker) lives inside `AddAppMatches` (`Endpoints/MatchesEndpoints.cs:17-33`).
- Write shapes:
  - `SaveChanges`: `WatchedMoviesService.cs` add/update, `WatchlistService.cs:65`.
  - `ExecuteDelete` autocommit: watched and watchlist remove.
  - Single `ExecuteUpdate`: profile city and display name (`ProfileService.cs:64-68`, `:90-94`).
  - One strategy-wrapped explicit transaction that calls the watched service *nested*: mark-watched (`WatchlistService.cs:113-153`).
- Recompute captures `start = Clock.Now()` right after `BEGIN` (`MatchService.cs:176-180`) and stamps `ComputedAt = start` forward-only (`:281-283`). Pending = profile complete AND (`ComputedAt` null OR `RequestedAt > ComputedAt`). This is evaluated in C# (`MatchService.cs:129-131`).
- `Clock.Now()` has 8 call sites in 6 `Services/` files. `TimeProvider` is used only by the queue and registered with `TryAddSingleton` in `AddAppMatches` (`MatchesEndpoints.cs:28`).
- The only hosted service is the worker (`MatchesEndpoints.cs:31`). Self-heal runs only in `GET /api/matches/status` for the caller (`:69-72`).
- Existing guards:
  - an 8-route theory (`tests/MovieDate.Tests/MatchRecomputeTests.cs:76-126`);
  - an 11-case error-outcome theory asserting unchanged stamps (`:128-161`);
  - queue tests with a manual `TimeProvider` (`:362-430`);
  - the no-worker fixture removes the worker by implementation type (`tests/MovieDate.Tests/PostgresAppFixture.cs:72-74`).
- CI runs backend, frontend and e2e, but `main` is unprotected. This plan does not change that (owner decision).

## Desired End State

- No endpoint file references `MatchRecomputeTrigger`. `WatchedMoviesService`, `WatchlistService` and `ProfileService` request recomputes themselves, on success only.
- Every write that changes a user's matches commits its pending stamp in the same transaction. A rollback leaves the stamps unchanged. The enqueue happens once, after commit.
- A recompute can no longer mark a user computed while missing a write that was stamped before the recompute started (see Critical Implementation Details).
- `Services/Clock.cs` is deleted. App time comes from the injected `TimeProvider`. `MatchesRequestedAt` and the recompute `start` come from Postgres `clock_timestamp()`, or from `TimeProvider` if the Phase 6 spike fails.
- When the app starts (web mode only, not `--migrate`), every DB-pending user is enqueued once.
- The `Match` model cannot gain a column without the upsert guard test failing. Today's one-direction gate behaviour is pinned by a test.
- `dotnet build movie-date.csproj` and `dotnet test tests/MovieDate.Tests` are green after every phase.

### Key Discoveries:

- Mark-watched nests `watched.AddAsync`/`UpdateRatingAsync` inside its own transaction (`WatchlistService.cs:123-130`). A service-level stamp must *join* an open transaction instead of opening one, and only the outermost caller may enqueue.
- The execution-strategy + explicit-transaction pattern already exists twice: `WatchlistService.cs:113-118` (with `verifySucceeded`) and `MatchService.cs:150-155`. It is required by `EnableRetryOnFailure` (`Data/DataServiceExtensions.cs:22-27`).
- Profile writes deliberately avoid tracked `AppUser` writes because of Identity's `ConcurrencyStamp` (`ProfileService.cs:55-60`). The stamp must also be an `ExecuteUpdate`, never a tracked write.
- `--migrate` exits before `app.Run()` (`Program.cs:22-25`), so a hosted startup step can never run in the Fly release command.
- `MatchRecomputeQueue.Enqueue` is idempotent per user (`MatchRecomputeQueue.cs:33-42`). A sweep running on 2 machines is harmless.
- PRD non-goal: no scheduled or batch recompute (`prd.md:97`). The sweep is recovery only: one shot per process start, never periodic.

## What We're NOT Doing

- Making CI jobs required status checks on `main` (owner decision: out of scope).
- C4 retry/backoff in the worker. The sweep (#3) plus `/status` gives failed jobs an eventual retry.
- Replacing the raw-SQL upsert (C7). It stays and only gets a guard.
- Changing the access gates or adding a shared "are matched" helper (C6). That is a domain question for the DDD notes. Only the characterization test is in scope.
- A generated TS client or contract snapshot tests (C8).
- Any index or migration. The sweep scans `AspNetUsers`, which is fine at current user counts.
- Marking the *candidate* side pending, and skipping redundant recomputes on unchanged values (non-candidates in research).
- A trigger interface or seam for service-level unit tests. Verification stays HTTP-level integration.
- Changing the `POST /api/matches/recompute` contract.

## Implementation Approach

Four PRs, in ranked order, each opened from its own branch with green CI before merge:

- **PR A:** Phase 1.
- **PR B:** Phases 2–4.
- **PR C:** Phases 5–6.
- **PR D:** Phases 7–8.

Each group starts with characterization tests that pass against today's code; the refactor then happens under them, one revertible commit per step. PR B is the core: the stamp moves into each write's transaction, and the recompute takes the requester's row lock before it captures `start`, so a stamp-before-commit can never be overtaken. PR C swaps the time source without changing behaviour, then moves the two pending stamps to the DB clock behind a spike. PR D lifts the pending rule into a queryable expression and adds the recovery step.

## Critical Implementation Details

**Timing & lifecycle: stamp-before-commit needs a row-lock handshake.** Today the stamp is taken *after* the write commits, which is why `RequestedAt > start` is safe. Once the stamp is inside the write's transaction, a recompute could capture `start` after the stamp but before the commit. It would then read the old data and still mark the user computed, a silent lost update. The fix has two halves:

- **Write side.** The stamp takes the requester's `AspNetUsers` row lock first (`SELECT … FOR NO KEY UPDATE`), reads the time *after* the lock is held, and only then runs the `ExecuteUpdate`.
- **Recompute side.** The recompute takes the same row lock as its first statement after `BEGIN`, then captures `start`.

As a result, a write is either already committed and visible to the recompute, or it waits for the recompute to commit and gets a later stamp.

The lock must be `FOR NO KEY UPDATE`, never `FOR UPDATE`. `Matches.UserId`/`CandidateId`, `WatchedMovies`, `WatchlistItems`, `Friendships` and `Messages` all have FKs to `AspNetUsers` (`AppDbContext.cs:64-152`). Every insert referencing a user takes `FOR KEY SHARE` on that user's row, and `FOR UPDATE` conflicts with it. The deadlock goes like this:

1. A's recompute holds `FOR UPDATE` on A, and B's recompute holds `FOR UPDATE` on B.
2. A's mirror upsert needs `KEY SHARE` on B, while B's needs it on A.

`FOR NO KEY UPDATE` still conflicts with the stamp's own non-key `UPDATE`, so the handshake holds, and it does not conflict with FK `KEY SHARE`.

Two shortcuts break this:

- Computing the time before the lock is held, e.g. as a client-side `SetProperty` value in the same statement that takes the lock.
- Using Postgres `now()`, which is transaction-start time.

This is why profile writes also move into a transaction rather than getting "one extra `SetProperty`".

**State sequencing: enqueue only after the outermost commit.** The stamp joins `db.Database.CurrentTransaction` when one exists. A service opens its own strategy transaction only when none is open. Mark-watched stamps once inside its transaction and enqueues once after `CommitAsync`. The nested watched calls must neither open a transaction nor enqueue.

## Phase 1: Guard tests (C7, C6)

### Overview

Two small tests that pin deliberate but fragile designs. They need no production change and ship as PR A.

### Changes Required:

#### 1. Match model vs upsert column guard

**File**: `tests/MovieDate.Tests/MatchesTests.cs`, or a new `tests/MovieDate.Tests/MatchUpsertGuardTests.cs`

**Intent**: Fail loudly when `Match` gains or loses a mapped column, so the developer must update the hand-typed column list in the raw-SQL upsert (`MatchService.cs:313-326`). Without the guard, a new nullable column would be silently left unwritten.

**Contract**: The test reads the column names of the `Match` entity from the EF model (`AppDbContext.Model`) and asserts set-equality with the 7 columns the upsert writes (`UserId`, `CandidateId`, `Score`, `SharedFavorites`, `SharedWatchlist`, `FirstMatchedAt`, `UpdatedAt`). The failure message points at `MatchService.UpsertMirroredAsync`.

#### 2. One-direction match characterization

**File**: `tests/MovieDate.Tests/FriendsTests.cs` and/or `tests/MovieDate.Tests/ConversationsTests.cs`

**Intent**: Pin today's behaviour of the caller-side gates (`FriendsService.cs:102`, `ConversationService.cs:39`) when only one direction of a match row exists. This makes any future change to the mirror assumption visible. It also feeds test-plan R2.

**Contract**: Use the no-worker fixture, so no recompute writes the mirror. Insert a single `Matches` row A→B directly. Both gates query `UserId == caller` (`FriendsService.cs:98-102`, `ConversationService.cs:37-41`), so today's expectations are:
- A → `POST /api/friends` {B} succeeds (2xx);
- B → `POST /api/friends` {A} returns 404;
- after A has befriended B: B → `GET /api/conversations/{A}` returns 404 (no B→A row), and A → `GET /api/conversations/{B}` returns 200.

This pins today's behaviour without changing it. If an observed code differs, record the observed one and note it.

### Success Criteria:

#### Automated Verification:

- Build passes: `dotnet build movie-date.csproj`
- Full test suite passes: `dotnet test tests/MovieDate.Tests`
- Temporarily adding a property to `Data/Match.cs` makes the guard test fail (revert afterwards)

#### Manual Verification:

- PR A opened from its own branch, CI green, merged

**Implementation Note**: After automated verification passes, pause for manual confirmation before Phase 2.

---

## Phase 2: Characterization tests for the recompute request

### Overview

Add the missing no-trigger and rollback cases that the C1/C2 move touches, green against today's code. This opens PR B.

### Changes Required:

#### 1. Missing error-outcome cases

**File**: `tests/MovieDate.Tests/MatchRecomputeTests.cs`

**Intent**: Cover the rollback paths that research found unguarded. They must keep the stamps unchanged and leave the user not pending.

**Contract**: Extend `Error_outcomes_do_not_request_a_recompute` (`:128-161`) with the two HTTP-reachable cases:
- watchlist-add of an already-listed movie → 409;
- mark-watched with an invalid rating → 400.

Both assert `GetStamps` is unchanged and `/status` is `(false, true)`. In-transaction rollbacks are not reachable over plain HTTP (they need a concurrent writer), so they are covered by item 2.

#### 2. Rollback keeps stamps

**File**: `tests/MovieDate.Tests/WatchlistTests.cs` (next to the existing rollback theory) or `tests/MovieDate.Tests/MatchRecomputeTests.cs`

**Intent**: Pin that a mark-watched transaction which rolls back after its nested watched write leaves both the data and the stamps exactly as before. This is the case where an in-transaction stamp would otherwise risk a phantom pending.

**Contract**: Reuse the `RemoveWatchlistEntryAfterRatingWrite` interceptor and the standalone-`AppDbContext` setup of `Mark_watched_rolls_back_rating_when_entry_is_removed_concurrently` (`WatchlistTests.cs:221-312`). The interceptor deletes the watchlist entry right after the rating write, so `removed == 0` forces a rollback. Assert that `WatchedMovies` and the user's `MatchesRequestedAt`/`MatchesComputedAt` are unchanged.
- In Phase 2 the service is built without the trigger.
- Phase 4 updates the test's service construction to pass the trigger (and `TimeProvider` in Phase 5), keeping the same assertions.

### Success Criteria:

#### Automated Verification:

- New tests pass against unchanged production code: `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests`
- Full suite passes: `dotnet test tests/MovieDate.Tests`

**Implementation Note**: After automated verification passes, pause for manual confirmation before Phase 3.

---

## Phase 3: Recompute module, stamp/enqueue split, recompute row lock

### Overview

Pure restructuring with no change to where writes trigger:

- recompute gets its own DI module;
- the trigger exposes the locked, transaction-joining stamp and a separate enqueue;
- the recompute takes the requester's row lock before `start`.

### Changes Required:

#### 1. `AddAppMatchRecompute()` extract

**File**: new `Endpoints/MatchRecomputeEndpoints.cs` (registration-only static class, per the module rule); `Endpoints/MatchesEndpoints.cs`; `Program.cs`

**Intent**: Move the options + `ValidateOnStart`, `TryAddSingleton(TimeProvider.System)`, queue, trigger and worker registration out of `AddAppMatches` into their own extension. Do this as its own commit, with no behaviour change.

**Contract**: `public static IServiceCollection AddAppMatchRecompute(this IServiceCollection services)`, called from `Program.cs` next to `AddAppMatches()`. The worker type name stays `MatchRecomputeWorker`, because the no-worker fixture removes it by type.

#### 2. Split the trigger

**File**: `Services/MatchRecomputeTrigger.cs`

**Intent**: Separate the stamp, which belongs inside the write's transaction, from the enqueue, which is in-memory and belongs after commit. Keep `RequestAsync` working for the endpoint callers until Phase 4 removes them.

**Contract**:
- `StampAsync(string userId, CancellationToken ct)` requires an open `db.Database.CurrentTransaction` and throws if there is none. It locks the user row (`SELECT … FOR NO KEY UPDATE`), takes the time *after* the lock (still `Clock.Now()` here), then runs `ExecuteUpdateAsync(SetProperty(MatchesRequestedAt, time))`.
- `Enqueue(string userId)` forwards to the queue.
- `RequestAsync` keeps today's semantics. Wrapping it in its own strategy transaction is acceptable.

#### 3. Recompute takes the row lock first

**File**: `Services/MatchService.cs`

**Intent**: Close the stamp-before-commit race described in Critical Implementation Details.

**Contract**: In `RecomputeInTransactionAsync`, the first statement after `BeginTransactionAsync` locks the requester's `AspNetUsers` row `FOR NO KEY UPDATE`. `start` is captured after that lock. A missing row still yields `NotFound`.

#### 4. Lock-handshake test

**File**: `tests/MovieDate.Tests/MatchRecomputeTests.cs` (no-worker fixture)

**Intent**: Prove that a recompute started while a stamped write is uncommitted waits for it and sees it.

**Contract**:
1. Users A and B share a city and a strongly rated movie.
2. In a DI scope from the fixture, open a transaction on the scoped `AppDbContext` *inside* `CreateExecutionStrategy().ExecuteAsync` (a user-initiated transaction outside the strategy throws under `EnableRetryOnFailure`). In it, add A's rating of the shared movie and call the real `MatchRecomputeTrigger.StampAsync(A)`, without committing yet.
3. Start `POST /api/matches/recompute` as A without awaiting it. Poll `pg_stat_activity` (raw `NpgsqlConnection` on `ConnectionString`) until a backend shows `wait_event_type = 'Lock'`, with a bounded timeout. Assert the request task has not completed. Do not use a fixed `Task.Delay` as the blocking check.
4. Commit. The recompute response now lists B, and A is not pending.

This test is red without item 3: the recompute never waits, so the poll times out.

### Success Criteria:

#### Automated Verification:

- Build passes: `dotnet build movie-date.csproj`
- Lock-handshake test passes: `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests`
- Full suite passes: `dotnet test tests/MovieDate.Tests`
- `AddAppMatches` no longer registers queue, trigger, worker or `TimeProvider` (code review of `Endpoints/MatchesEndpoints.cs`)

**Implementation Note**: After automated verification passes, pause for manual confirmation before Phase 4.

---

## Phase 4: Service-owned recompute requests

### Overview

Move "successful write ⇒ stamp in transaction, enqueue after commit" into the three write services, then delete every endpoint call site. This closes PR B.

### Changes Required:

#### 1. Profile writes

**File**: `Services/ProfileService.cs`, `Endpoints/ProfileEndpoints.cs`

**Intent**: The city and display-name setters stamp inside the same transaction as their `ExecuteUpdate` and enqueue after commit, on success only.

**Contract**:
- `ProfileService` takes `MatchRecomputeTrigger` in its primary constructor.
- Each setter runs its update + `StampAsync` inside a strategy-wrapped explicit transaction, keeping the existing `ConcurrencyStamp` rotation and FK-violation → `NotFound` mapping.
- `Enqueue` runs after commit only when the outcome is `Success`.
- `ToTriggeringResult` and the trigger parameters are removed from `ProfileEndpoints.cs`.

#### 2. Watched writes

**File**: `Services/WatchedMoviesService.cs`, `Endpoints/WatchedMoviesEndpoints.cs`

**Intent**: Add, update-rating and remove each commit their change and the stamp together.

**Contract**:
- If `db.Database.CurrentTransaction` is null, the method runs its write + `StampAsync` in a strategy-wrapped transaction and enqueues after commit on `Success`.
- If a transaction is already open (the mark-watched caller), it stamps in that transaction and does **not** enqueue.
- Existing outcome mapping (Duplicate on unique violation, NotFound on FK violation, validation order) is unchanged.
- Trigger parameters and the 3 `RequestAsync` call sites are removed from the endpoints.

#### 3. Watchlist writes and mark-watched

**File**: `Services/WatchlistService.cs`, `Endpoints/WatchlistEndpoints.cs`

**Intent**: Add and remove follow the same pattern. Mark-watched stamps exactly once (via the nested watched call, inside its existing transaction) and enqueues exactly once, after `CommitAsync`, on success.

**Contract**:
- `WatchlistService` takes `MatchRecomputeTrigger`.
- Mark-watched keeps its `verifySucceeded` and rollback/`ChangeTracker.Clear()` behaviour; a rollback discards the stamp with the data.
- The 3 `RequestAsync` call sites are removed from the endpoints.

#### 4. Remove the old entry point

**File**: `Services/MatchRecomputeTrigger.cs`

**Intent**: Once no caller is left, delete `RequestAsync` so a future write cannot bypass the transactional stamp.

**Contract**: The trigger exposes only `StampAsync` and `Enqueue`. Update the XML doc to describe the service-owned, in-transaction contract.

### Success Criteria:

#### Automated Verification:

- Build passes: `dotnet build movie-date.csproj`
- Full suite passes, including the 8-route theory, the extended error-outcome theory and the rollback test: `dotnet test tests/MovieDate.Tests`
- No endpoint references the trigger: `grep -rn "MatchRecomputeTrigger\|RequestAsync\|ToTriggeringResult" Endpoints/` matches only the `AddAppMatchRecompute` registration
- Format clean: `dotnet format --verify-no-changes`

#### Manual Verification:

- Locally (`docker compose up -d`, `dotnet run`), rating a movie shared with another user shows the matches page as pending, then updated, with no manual recompute
- PR B opened from its own branch, CI green (backend, frontend, e2e), merged

**Implementation Note**: After automated verification passes, pause for manual confirmation before Phase 5.

---

## Phase 5: Injected `TimeProvider` everywhere

### Overview

Replace the static `Clock` with the injected `TimeProvider`, one file per commit, with no behaviour change. This opens PR C.

### Changes Required:

#### 1. App-wide registration and helper

**File**: `Program.cs` or a small app-level extension; new helper in `Services/` (e.g. `TimeProviderExtensions.cs`)

**Intent**: Register `TimeProvider.System` once at app level instead of inside the recompute module. Provide one helper that keeps the µs truncation, because Postgres `timestamptz` stores microseconds.

**Contract**:
- `TryAddSingleton(TimeProvider.System)` moves out of `AddAppMatchRecompute`.
- An extension such as `DateTimeOffset GetUtcNowMicroseconds(this TimeProvider)` has the same semantics as today's `Clock.Now()`.

#### 2. Migrate the call sites

**File**: `Services/MatchRecomputeTrigger.cs`, `Services/WatchlistService.cs`, `Services/ConversationService.cs`, `Services/FriendsService.cs`, `Services/WatchedMoviesService.cs`, `Services/MatchService.cs`

**Intent**: Each service takes `TimeProvider` in its primary constructor and uses the helper. All 8 `Clock.Now()` sites are migrated, then `Services/Clock.cs` is deleted.

**Contract**: No `Clock` type remains. Live debounce tests keep the real `TimeProvider.System`. The queue tests' manual `TimeProvider` keeps working.

### Success Criteria:

#### Automated Verification:

- Build passes: `dotnet build movie-date.csproj`
- Full suite passes: `dotnet test tests/MovieDate.Tests`
- No static clock left: `grep -rn "Clock.Now()" Services/` returns nothing, and `Services/Clock.cs` does not exist

**Implementation Note**: After automated verification passes, pause for manual confirmation before Phase 6.

---

## Phase 6: DB clock for the pending stamps (spike-gated)

### Overview

Take `MatchesRequestedAt` and the recompute `start` from one clock, Postgres `clock_timestamp()` read after the row lock. This removes cross-machine skew between the 2 Fly machines. The phase starts with a spike; if the spike fails, fall back to `TimeProvider` and record why. This closes PR C.

### Changes Required:

#### 1. Spike

**File**: throwaway test, or a first commit of `tests/MovieDate.Tests/MatchRecomputeTests.cs`

**Intent**: Prove that, inside an open transaction and after `SELECT … FOR NO KEY UPDATE`, a `SELECT clock_timestamp()` read through EF (`Database.SqlQuery<DateTimeOffset>` or equivalent) returns a UTC value with µs precision that round-trips unchanged through `MatchesRequestedAt`/`MatchesComputedAt`, and works under the retrying execution strategy.

**Contract**: The result is recorded as a short note in this plan's Phase 6 block: pass → continue; fail → use `TimeProvider.GetUtcNowMicroseconds()` for both stamps and stop here.

**Spike result (2026-11-30): pass.** Inside `CreateExecutionStrategy().ExecuteAsync` + `BeginTransactionAsync`, after `SELECT 1 … FOR NO KEY UPDATE`, `SqlQueryRaw<DateTimeOffset>("SELECT clock_timestamp() AS \"Value\"")` returned UTC (`Offset == 0`) at µs precision (`Ticks % 10 == 0`); written to `MatchesRequestedAt` and `MatchesComputedAt`, committed and read back, it was identical. No `DateTime`/`Kind` workaround needed. Kept as `MatchRecomputeTestsWithoutWorker.Db_clock_read_after_row_lock_round_trips_through_the_stamps`, pointed at the production helper `UserRowLockExtensions.LockUserAndReadDbTimeAsync`.

#### 2. One DB-time helper for both stamps

**File**: `Services/MatchRecomputeTrigger.cs`, `Services/MatchService.cs` (or a shared internal helper in `Services/`)

**Intent**: `StampAsync` and `RecomputeInTransactionAsync` both read the time from the database in a separate statement *after* taking the row lock.

**Contract**:
- Order: lock statement → `SELECT clock_timestamp()` → use the value.
- Never `now()` (transaction start), and never inside the locking statement's own projection (evaluated before the lock wait).
- Other timestamps (`AddedAt`, `CreatedAt`, `UpdatedAt`, upsert `UpdatedAt`) stay on `TimeProvider`.

### Success Criteria:

#### Automated Verification:

- Spike result recorded in this phase block
- Full suite passes, including the lock-handshake test and the 8-route theory: `dotnet test tests/MovieDate.Tests`
- Build passes: `dotnet build movie-date.csproj`

#### Manual Verification:

- PR C opened from its own branch, CI green, merged

**Implementation Note**: After automated verification passes, pause for manual confirmation before Phase 7.

---

## Phase 7: Shared pending predicate

### Overview

Lift the pending rule into one queryable expression used by `GetStatusAsync`, pinned by the existing status tests. This opens PR D.

### Changes Required:

#### 1. Predicate

**File**: `Services/MatchService.cs` (or `Services/MatchPending.cs`)

**Intent**: One definition of "pending" that the status endpoint and the sweep both use, so the two cannot drift.

**Contract**: `public static readonly Expression<Func<AppUser, bool>>`, equal to: profile complete (`CityId != null && DisplayName != null`) AND (`MatchesComputedAt == null` OR (`MatchesRequestedAt != null` AND `MatchesRequestedAt > MatchesComputedAt`)). It must translate to SQL. `GetStatusAsync` uses it in its projection, and its return contract is unchanged.

### Success Criteria:

#### Automated Verification:

- Existing status and self-heal tests pass unchanged (`MatchRecomputeTests.cs:214-239` and the 8-route theory): `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests`
- Full suite passes: `dotnet test tests/MovieDate.Tests`

**Implementation Note**: After automated verification passes, pause for manual confirmation before Phase 8.

---

## Phase 8: Startup recovery sweep

### Overview

A one-shot step at process start enqueues every DB-pending user. Record the owner's answer to the `roadmap.md:171` unknown. This closes PR D.

### Changes Required:

#### 1. Recovery hosted step

**File**: new `Services/MatchRecoverySweep.cs`; `Endpoints/MatchRecomputeEndpoints.cs` (registration)

**Intent**: Recover queued work lost on restart or deploy, and failed jobs from a previous process, without waiting for the user to open `/matches`. Framed and documented as recovery, not a scheduled batch (`prd.md:97`).

**Contract**:
- A `BackgroundService` that runs once after start, so it never delays startup or `/health`.
- It queries user ids matching the Phase 7 predicate, calls `queue.Enqueue` for each, and exits.
- It never repeats, never recomputes inline, and logs the count at Information.
- It is registered in `AddAppMatchRecompute()`. It does not run in `--migrate` mode by construction.

#### 2. Boot test

**File**: `tests/MovieDate.Tests/MatchRecomputeTests.cs` (or a dedicated fixture)

**Intent**: Prove that a user who is pending in the DB when the host starts gets recomputed with no request from them.

**Contract**: A second host over the existing container. This is a new test pattern; no test creates one today (`PostgresAppFixture.cs:39-43` starts the host while migrating).
1. Using the shared fixture's database, create a profile-complete user plus a partner, then set the user's `MatchesRequestedAt > MatchesComputedAt` with raw SQL on `fixture.ConnectionString`.
2. Start a fresh `WebApplicationFactory<Program>` configured like the fixture (`UseSetting` for `ConnectionStrings` and the `MatchRecompute__*` timings) and touch its `Services` to boot it. Dispose it at the end of the test.
3. `WaitUntil` the user's `ComputedAt` advances and `/status` is `(false, true)`.

Two workers share the database during this test. That is harmless, because enqueue and upsert are idempotent.

#### 3. Record the owner decision

**File**: `context/foundation/roadmap.md`

**Intent**: Answer the S-06 unknown at `:171` in place: "heal on next write or view" was not enough on its own; a startup recovery sweep was added by `refactor-opportunities`.

**Contract**: Edit only that Unknowns bullet. S-06's status stays `done`.

### Success Criteria:

#### Automated Verification:

- Boot test passes: `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests`
- Full suite passes: `dotnet test tests/MovieDate.Tests`
- Build passes: `dotnet build movie-date.csproj`
- Format clean: `dotnet format --verify-no-changes`

#### Manual Verification:

- Locally: stamp a user pending in the DB (`docker compose` Postgres), restart `dotnet run`, and the log shows the sweep count and the user's matches recompute without opening `/matches`
- PR D opened from its own branch, CI green, merged

---

## Testing Strategy

### Integration Tests (Testcontainers, HTTP-level):

- No-trigger cases on watchlist-add 409, mark-watched 400 and mark-watched rollback; rollback keeps stamps (Phase 2).
- Lock handshake: a recompute waits for an uncommitted stamped write and sees it (Phase 3).
- The 8-route trigger theory and 11+ case error-outcome theory survive every phase unchanged in intent.
- Boot with a DB-pending user → recomputed (Phase 8).
- Guards: Match model vs upsert columns; one-direction match rows at the gates (Phase 1).

### Unit Tests:

- Queue tests with a manual `TimeProvider` stay as they are. No new seam is introduced.

### Manual Testing Steps:

1. After PR B: rate a movie shared with a second local user; the matches page shows pending, then the updated list.
2. After PR D: mark a user pending in the DB, restart the app, and confirm the log line and the recompute.
3. After each PR: CI green on the PR before merging.

## Performance Considerations

- Writes for a user now briefly wait while that same user's recompute holds the row lock (tens of ms). Because the lock is `FOR NO KEY UPDATE`, FK checks from other users' recomputes, friend requests and messages (`FOR KEY SHARE`) are not blocked. `Matches` rows are still written in ordered fashion, so the deadlock-avoidance ordering is unchanged.
- Each trigger write gains one lock statement and one time read (Phase 6) inside its transaction.
- The sweep runs one scan of `AspNetUsers` per process start. No index, by decision.

## Migration Notes

No schema change and no migration, so every PR is schema-safe to roll out one machine at a time, and old and new code agree on the meaning of both stamps. The mixed window during a rolling deploy is not race-free, though:
- **PR B.** An old machine's recompute takes no row lock, so it can still overtake a new machine's in-transaction stamp. That is the same lost-update race #1 closes, limited to the rollout minutes.
- **PR C.** App-clock and DB-clock stamps mix briefly, which is today's skew risk.

Both heal the usual way: on the user's next write or `/status` call, and after PR D also at the next process start. The first deploy of PR D enqueues every pending user once, including never-computed accounts with complete profiles. That is intended.

## References

- Research and ranking: `context/changes/refactor-opportunities/research.md`
- Source analysis: `context/changes/match-flow-analysis/research.md`
- S-06 decisions: `context/archive/2026-11-03-async-match-recompute/plan.md:37-53,110-115`, `plan-brief.md:52`
- Strategy + transaction pattern: `Services/WatchlistService.cs:113-194`, `Services/MatchService.cs:147-162`
- Constraints: `context/foundation/prd.md:97`, `context/foundation/lessons.md:5-10`, `context/foundation/roadmap.md:171`

## Progress

> Convention: `- [ ]` pending, `- [x]` done. Append ` — <commit sha>` when a step lands. Do not rename step titles. See `references/progress-format.md`.

### Phase 1: Guard tests (C7, C6)

#### Automated

- [x] 1.1 Build passes: `dotnet build movie-date.csproj` — ef02d45
- [x] 1.2 Full test suite passes: `dotnet test tests/MovieDate.Tests` — ef02d45
- [x] 1.3 Temporarily adding a property to `Data/Match.cs` makes the guard test fail (revert afterwards) — ef02d45

#### Manual

- [x] 1.4 PR A opened from its own branch, CI green, merged — a1f641a

### Phase 2: Characterization tests for the recompute request

#### Automated

- [x] 2.1 New tests pass against unchanged production code: `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests` — 1a96592
- [x] 2.2 Full suite passes: `dotnet test tests/MovieDate.Tests` — 1a96592

### Phase 3: Recompute module, stamp/enqueue split, recompute row lock

#### Automated

- [x] 3.1 Build passes: `dotnet build movie-date.csproj` — 213d495
- [x] 3.2 Lock-handshake test passes: `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests` — 213d495
- [x] 3.3 Full suite passes: `dotnet test tests/MovieDate.Tests` — 213d495
- [x] 3.4 `AddAppMatches` no longer registers queue, trigger, worker or `TimeProvider` (code review of `Endpoints/MatchesEndpoints.cs`) — 213d495

### Phase 4: Service-owned recompute requests

#### Automated

- [x] 4.1 Build passes: `dotnet build movie-date.csproj` — ce3bdbc
- [x] 4.2 Full suite passes, including the 8-route theory, the extended error-outcome theory and the rollback test: `dotnet test tests/MovieDate.Tests` — ce3bdbc
- [x] 4.3 No endpoint references the trigger: `grep -rn "MatchRecomputeTrigger\|RequestAsync\|ToTriggeringResult" Endpoints/` matches only the `AddAppMatchRecompute` registration — ce3bdbc
- [x] 4.4 Format clean: `dotnet format --verify-no-changes` — ce3bdbc

#### Manual

- [ ] 4.5 Locally (`docker compose up -d`, `dotnet run`), rating a movie shared with another user shows the matches page as pending, then updated, with no manual recompute
- [x] 4.6 PR B opened from its own branch, CI green (backend, frontend, e2e), merged — 2b90415

### Phase 5: Injected `TimeProvider` everywhere

#### Automated

- [x] 5.1 Build passes: `dotnet build movie-date.csproj` — 8283160
- [x] 5.2 Full suite passes: `dotnet test tests/MovieDate.Tests` — 8283160
- [x] 5.3 No static clock left: `grep -rn "Clock.Now()" Services/` returns nothing, and `Services/Clock.cs` does not exist — 8283160

### Phase 6: DB clock for the pending stamps (spike-gated)

#### Automated

- [x] 6.1 Spike result recorded in this phase block — a4ea00c
- [x] 6.2 Full suite passes, including the lock-handshake test and the 8-route theory: `dotnet test tests/MovieDate.Tests` — a4ea00c
- [x] 6.3 Build passes: `dotnet build movie-date.csproj` — a4ea00c

#### Manual

- [x] 6.4 PR C opened from its own branch, CI green, merged — d3f35e0

### Phase 7: Shared pending predicate

#### Automated

- [x] 7.1 Existing status and self-heal tests pass unchanged (`MatchRecomputeTests.cs:214-239` and the 8-route theory): `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests` — 43c1325
- [x] 7.2 Full suite passes: `dotnet test tests/MovieDate.Tests` — 43c1325

### Phase 8: Startup recovery sweep

#### Automated

- [x] 8.1 Boot test passes: `dotnet test tests/MovieDate.Tests --filter FullyQualifiedName~MatchRecomputeTests` — 7d364fe
- [x] 8.2 Full suite passes: `dotnet test tests/MovieDate.Tests` — 7d364fe
- [x] 8.3 Build passes: `dotnet build movie-date.csproj` — 7d364fe
- [x] 8.4 Format clean: `dotnet format --verify-no-changes` — 7d364fe

#### Manual

- [ ] 8.5 Locally: stamp a user pending in the DB (`docker compose` Postgres), restart `dotnet run`, and the log shows the sweep count and the user's matches recompute without opening `/matches`
- [x] 8.6 PR D opened from its own branch, CI green, merged — 73a11d7
