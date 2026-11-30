---
artifact: domain-glossary
created: 2026-11-30
source: context/domain/domain-distillation.md
---

# Glossary: MovieDate

Use these words in code, tests, commits and conversations. When a name in
the code differs from the term, the term wins in new code; renaming old code
is a separate decision.

## Matching

| term | means | name in code | don't call it |
|---|---|---|---|
| match pair | The match itself: two users matched symmetrically, with one score; both directions exist together or not at all. | two mirrored `Match` rows, `UpsertMirroredAsync` (no type) | per-user match; „friend” |
| match list | A view of all match pairs one user belongs to, ranked by score; pairs are only added or re-scored, never removed. | rows of `Matches` by `UserId` (no type) | „Dopasowanie” for the score |
| match entry | One row of a match pair as seen from one side, with its score and shared-movie counts. | `Match` | an independent match (it never exists without its mirror) |
| candidate | The other user in a match entry. | `Match.CandidateId`, `ScoredCandidate` | `UserId` (in `MatchResponse`), match (as a person) |
| compatibility score | Score 0–100 that is half taste and half proximity; symmetric for both users. | `MatchScoringService.Score`, `Match.Score` | „Dopasowanie” (UI label), rating |
| taste | How much two users share in favorites and watchlists, from 0 to just under 1. | `MatchScoringService.Taste` | similarity |
| proximity | Closeness of two home cities; 1 in the same city, never 0. | `MatchScoringService.Proximity` | distance (distance is the input, never shown) |
| favorite | A movie the user rated 7 or higher. | `FavoriteThreshold` (no type) | highly-rated, favourite, top movie |
| strong candidate | A candidate sharing at least one favorite or watchlist movie. | `IsStrong` | good match |
| top-up | Filling a short list with the closest non-strong users up to 5 entries. | `MinListSize` | fallback list, empty-state |
| eligible user / profile complete | A user with both a home city and a display name; only they can match or be matched. | `ProfileComplete`, `ProfileIncomplete` (predicate, no type) | active user, valid profile |
| recompute | Rebuilding one user's match entries from current data, in the background after their write. | `MatchService.RecomputeAsync`, `MatchRecomputeWorker` | refresh, request a match (removed), sync |
| on-demand recompute | The synchronous recompute endpoint kept for scripts and tests. | `POST /api/matches/recompute` | background recompute |
| pending | A user whose match list is older than their last relevant write. | `MatchPending.IsPending`, `MatchesRequestedAt` > `MatchesComputedAt` | stale, dirty; the login form's loading flag |
| recovery sweep | One pass at process start that re-queues every pending user. | `MatchRecoverySweep` | batch job, scheduler |

## Movie taste profile

| term | means | name in code | don't call it |
|---|---|---|---|
| watched movie | A catalog movie the user has seen, with exactly one rating. | `WatchedMovie`, `/api/watched` | rating (the row), movie (the screen) |
| rating | Whole number 1–10 the user gives a watched movie. | `WatchedMovie.Rating` | score |
| want-to-watch list | Catalog movies the user wants to see; independent of watched movies. | `WatchlistItem`, `/api/watchlist` | favorites, wishlist |
| mark watched | Moving a movie from the want-to-watch list to watched movies with a rating, in one step; overwrites an existing rating. | `MarkWatchedAsync` („Obejrzałem”) | watched (the state) |
| movie catalog | The seeded, read-only list of movies users pick from. | `Movie`, `MovieCatalogSeeder` | free-text movie |

## Location

| term | means | name in code | don't call it |
|---|---|---|---|
| home city | A Polish locality from the seeded list; the only location other users ever see. | `City`, `AppUser.CityId` | location, address, county, voivodeship (level) |
| coordinates | A city's latitude and longitude, used only for proximity and never sent to clients. | `City.Latitude`, `City.Longitude` | exact location |

## Social & messaging

| term | means | name in code | don't call it |
|---|---|---|---|
| display name | The public name (1–40 characters) other users see instead of the email. | `AppUser.DisplayName` | username, email |
| friend | A candidate the user added from their own match list; one-sided. | `Friendship` | someone who added me; conversation partner |
| added me | A user who added the current user as a friend, not added back. | `FriendsResponse.AddedMe` | friend |
| pair gate | Two users may talk only if a match entry exists and either one has added the other. | `ConversationService.CanTalkAsync` | friendship check |
| conversation | All messages between two users who pass the pair gate (no entity of its own). | `ConversationService`, `/api/conversations/{userId}` | chat, thread, friends page |
| message | A stored text (1–2000 characters) from one user to another, fetched on request. | `Message` | chat message (no realtime) |
