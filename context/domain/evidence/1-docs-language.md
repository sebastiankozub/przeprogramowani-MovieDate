# Evidence: language in the documents

Źródło: wyłącznie dokumenty z `0-documents.md`; kod nie był otwierany. Wszystkie cytaty i numery linii zweryfikowane w tej sesji. Terminy zostawione w języku źródła (EN w dokumentach, PL w copy UI cytowanym przez dokumenty).

**Przeczytane w całości (requirements):** `context/foundation/prd.md` (102 l.), `context/foundation/shape-notes.md` (151 l.).
**Reference/engineering (tylko reguły i słowa biznesowe):** `context/foundation/roadmap.md` (całość, 245 l.), `context/foundation/lessons.md`, `context/foundation/tech-stack.md`, `context/foundation/test-plan.md` (l. 20-62, mapa ryzyk), `Data/Seed/cities.json` i `Data/Seed/movies.json` (kształt rekordu, pierwsze rekordy).
**Narrative — próbka czytana (11):** plan-brief wszystkich 6 slice'ów biznesowych w `context/archive/` (register-and-login, rate-watched-movies, set-home-city, want-to-watch-list, ranked-match-list, async-match-recompute, first-message-to-friend — 7 plików); fragmenty reguł w `ranked-match-list/plan.md`, `async-match-recompute/plan.md`, `first-message-to-friend/plan.md` (grep po regułach + odczyt sekcji); `first-message-to-friend/research.md` (grep); `context/changes/match-flow-analysis/research.md` (Summary, Feature overview, sekcje E, Technical debt, Architecture Insights, Open Questions); `context/changes/refactor-opportunities/change.md`, `plan-brief.md`, `research.md` (C6, l. 206-224).
**Narrative — tylko tytuły:** `2026-11-02-prod-postgres-connection/*`, wszystkie `reviews/*` w archiwum, `context/changes/bootstrap-verification/verification.md`, `context/changes/testing-ci-quality-gates/*`, `context/changes/testing-critical-path-e2e/*`, `refactor-opportunities/plan.md` (poza l. 58), `reviews/*` w `refactor-opportunities`. Powód: infrastruktura/testy/CI, brak nowych rzeczowników biznesowych w tytułach.
**Pominięte:** `infrastructure.md`, `deploy-plan.md`, `stack-assessment.md`, `test-stack.md` (engineering, bez reguł biznesowych w tytułach sekcji); `CLAUDE.md` (tylko wskazuje na foundation); brak root README (wg `0-documents.md:14`).

## Terms

| term | variants | kind | definition (quoted) | source |
|---|---|---|---|---|
| user | "plain \"user\"", Singles | role | "every authenticated user is a plain \"user\" with the same capabilities; no admin/moderator role yet" | `context/foundation/prd.md:90`; persona `prd.md:26` |
| unauthenticated visitor | logged-out visitor | role | "Unauthenticated visitors cannot reach any matching, profile, or messaging functionality — login is required before any gated route." | `prd.md:90`; `roadmap.md:98` |
| register / log in | register/login, login | operation | "User can register and log in (email + password / OAuth)." | `prd.md:56`; email+password only: `roadmap.md:225` |
| movie catalog | movie table, local seeded catalog, catalog | entity (reference data) | "movies come from a local seeded catalog with IDs" | `prd.md:94`; `prd.md:59`; shape: "movie table in the database" `shape-notes.md:101`; ~500 films z Wikidata `archive/2026-11-02-rate-watched-movies/plan-brief.md:22` |
| movie | film, title (Polish `title` + `originalTitle`) | entity (reference data) | brak definicji; rekord seed: `wikidataId`, `title`, `originalTitle`, `year` | `Data/Seed/movies.json:2-7` |
| watched movie | rated movie, rated list, "Obejrzane filmy" (UI) | entity | "User can add, edit, or remove a watched movie and its rating, selected from a movie catalog (not free text)." | `prd.md:58`; UI `rate-watched-movies/plan-brief.md:15` |
| rating | rated, rating scale | value | "Integers 1–10" | `archive/2026-11-02-rate-watched-movies/plan-brief.md:21`; PRD nie definiuje skali: `roadmap.md:118` |
| highly-rated movie | favorite, favourite, shared favorites (`H`) | value / policy | "Favorite = a movie the user rated **≥ 7**. Shared favorites `H` = movies both users rated ≥ 7." | `archive/2026-11-03-ranked-match-list/plan.md:48`; brief: "Both users rated it ≥ 7" `ranked-match-list/plan-brief.md:21`; PRD bez definicji `prd.md:64` |
| "want to watch" list | watchlist, want-to-watch list, "Do obejrzenia" (UI), shared watchlist (`W`) | entity | "User can add or remove a movie on their \"want to watch\" list; shared watchlist movies feed into the matching algorithm (FR-005)" | `prd.md:60`; `ranked-match-list/plan.md:48` |
| "movie to watch together" | — | thesis/value | "watchlist overlap is folded into matching as a \"movie to watch together\" signal" | `prd.md:61` |
| mark watched | "Obejrzałem" (UI), atomic move | operation | "One endpoint `POST /api/watchlist/{id}/watched {rating}` — adds the rating and removes the entry in one transaction" | `archive/2026-11-03-want-to-watch-list/plan-brief.md:22`; `:7` |
| city | home city, location, "Nazwa (województwo)" label | entity (reference data) + user attribute | "User can set their city, selected from a predefined list of Polish cities/counties/voivodeships with associated geographic coordinates (MVP scoped to Poland only)." | `prd.md:62`; zawężenie: "Localities only (no counties/voivodeships)" `set-home-city/plan-brief.md:23` |
| voivodeship | województwo, counties | value | część etykiety miasta: "label \"Nazwa (województwo)\"" | `set-home-city/plan-brief.md:25`; `prd.md:95` |
| coordinates | exact location, geographic coordinates | value (private) | "coordinates are stored but never shown to other users" | `roadmap.md:125`; `prd.md:37` |
| city-level location | city-level granularity | policy | "only city-level location is used for matching and ever surfaced" | `prd.md:37`; `prd.md:76` |
| display name | name, public identity | value (user attribute) | "`/profile` lets the user set a display name (1–40 chars)" ; "No uniqueness constraint on display names." | `ranked-match-list/plan.md:17`, `:40`; powód: "No email leak to strangers" `ranked-match-list/plan-brief.md:29` |
| profile | "Profil" (UI), profile complete / incomplete | entity / state | "`profileComplete = CityId != null && DisplayName != null`" | `archive/2026-11-03-async-match-recompute/plan.md:48`; `ProfileIncomplete` (409) `ranked-match-list/plan.md:56` |
| match | matched user, matched candidate | entity / relation (dwuznaczne — patrz Multiple meanings) | PRD: "add a matched user as a friend" ; plan: "a stored, append-only, two-way list" | `prd.md:31`; `ranked-match-list/plan-brief.md:15` |
| match list | matched list, ranked list, "Dopasowania" (UI) | entity | "a running, append-only list of candidates scored on shared highly-rated movies, shared watchlist movies, and geographic proximity" | `prd.md:64`; "a ranked list of people they've ever matched with, not a single yes/no verdict" `prd.md:82` |
| candidate | candidate user, matched candidate | role | "Output: a growing, append-only list of candidate users, each with a composite compatibility score" | `prd.md:82` |
| strong match / strong candidate | strong | value / state | "**Strong** candidate = `H + W ≥ 1`." | `ranked-match-list/plan.md:52`; PRD używa bez definicji `prd.md:50`, `:64` |
| request a match | on-demand match, "Szukaj dopasowań" (UI, usunięte) | operation (wycofana — patrz Conflicts) | "**When** they request a match" | `prd.md:45`; `shape-notes.md:74` |
| compatibility score | score, composite score, score 0–100 | measure | "computes a compatibility score between two users by combining shared movie taste ... with geographic proximity" ; "Score = `50·t + 50·p`, range (0, 100]" | `prd.md:80`; `ranked-match-list/plan.md:51` |
| taste | movie taste, shared movie taste, taste overlap | measure | "Taste `t = r / (r + 4)` with `r = 2H + W`" | `ranked-match-list/plan.md:49`; teza `prd.md:22` |
| proximity | geographic proximity, distance-decayed score, decay curve | measure | "same city scores near the maximum, ~100km scores roughly half, ~500km scores roughly a quarter, and the score approaches but never reaches zero at any distance" | `prd.md:84`; formuła `ranked-match-list/plan-brief.md:24` |
| fallback | cold-start fallback, top up, top-up, closest available candidates | policy | "If no strong matches exist, the closest available candidates are shown instead of an empty result (fallback, not a hard empty-state)" | `prd.md:50`; doprecyzowanie: "top up with closest users to 5" `ranked-match-list/plan-brief.md:25` |
| eligibility | eligible candidates | policy | "Eligible candidates = every other user with a city and a display name." | `ranked-match-list/plan.md:57`; `plan-brief.md:26` |
| mirror | symmetry, mirrored, two-way | policy | "For every row `A → X` written or re-scored, upsert the mirror `X → A` with the same score and counts" | `ranked-match-list/plan.md:61`; `plan-brief.md:28` |
| recompute | match recompute, asynchronous recompute, refresh | operation | "Adding, editing, or removing a watched movie triggers an asynchronous recompute of that user's match results — the write itself responds without waiting for the recompute to finish." | `prd.md:58`; `prd.md:86` |
| pending | "Trwa aktualizacja dopasowań…" (UI), pending stamps, `MatchesRequestedAt` / `MatchesComputedAt` | state | "Pending = profile complete and (`ComputedAt` null or `RequestedAt > ComputedAt`)." | `async-match-recompute/plan-brief.md:37`; `async-match-recompute/plan.md:48` |
| debounce | bursts | policy (techniczna) | "Debounce: ~2 s quiet, max ~5 s" | `async-match-recompute/plan-brief.md:22` |
| self-heal / recovery sweep | heal on next write/view, startup recovery sweep | operation | "a startup recovery sweep ... re-enqueues every DB-pending user once per process start" | `roadmap.md:171`; `refactor-opportunities/plan-brief.md:50`; self-heal `match-flow-analysis/research.md:41` |
| friend | add as friend, friendship, "Znajomi", "Dodali Cię do znajomych", "Dodaj do znajomych" (UI) | entity / relation | "User can add a matched candidate as a friend; on MVP this is one-sided (no mutual acceptance required) and unlocks messaging with that candidate." | `prd.md:66`; UI `first-message-to-friend/plan-brief.md:20-21` |
| mutual acceptance | mutual friend acceptance | operation (non-goal) | "mutual-acceptance flow is a future refinement" | `prd.md:67`; `roadmap.md:227` |
| message | messages, message history, conversation, "Napisz" (UI) | entity | "User can send a message to a friend and view the stored message history with them. Messages are persisted records the user retrieves on request — there is no live delivery mechanism." | `prd.md:68`; "Conversation model: Address by other user's id; no Conversations table" `first-message-to-friend/plan-brief.md:35` |
| pair gate | gate, "Matches are the gate" | policy | "**Pair gate** = `Matches(me, other)` exists AND (`Friendships(me, other)` OR `Friendships(other, me)`)." | `archive/2026-11-03-first-message-to-friend/plan.md:52`; `:11` |
| moderation | block/report, reported profiles, banning | operation (non-goal) | "No moderation (block/report) on MVP" | `prd.md:96`; `prd.md:90` |
| demo accounts | demo-01..10 | (pomocnicze, nie domena) | "a Node script fills production with demo accounts through the public API" | `ranked-match-list/plan.md:44` |
| north star | — | thesis | "**S-08: User sends a first message to a friend they found through their match list**" | `roadmap.md:36` |
| film/cinema fans | committed film/cinema fans | thesis | "The niche of committed film/cinema fans is underserved" | `prd.md:22`; `prd.md:26` |

## Lifecycles

**Watched movie** (evidence): add → edit rating → remove. "add a watched movie with a rating, edit the rating, remove it" (`roadmap.md:111`). Warunki: wybór z katalogu (`prd.md:58`), skala 1–10 (`rate-watched-movies/plan-brief.md:21`), "Duplicate add | 409 + message; rating changes only via PUT" (`:25`). Każde przejście wyzwala recompute (`prd.md:58`). Wejście alternatywne: z watchlisty przez mark watched (`want-to-watch-list/plan-brief.md:22`).

**Watchlist item** (evidence): add → remove | mark watched (przeniesienie do rated list). "anything but success rolls back ... Entry never lost on a failed move" (`want-to-watch-list/plan-brief.md:23`). Listy są niezależne: "a movie may be on both; neither blocks the other" (`:21`). Brak edycji (brak treści do edycji — inference).

**User profile / city / display name** (evidence): unset → set → changed; nigdy nie czyszczone. "City can be changed, not cleared; nudge (not a block) while unset" (`set-home-city/plan-brief.md:26`); "No clearing of the display name (set/change only, like the city)" (`ranked-match-list/plan.md:39`). Stan pochodny: profile incomplete → complete (`async-match-recompute/plan.md:48`). Zmiana city lub display name wyzwala recompute (`async-match-recompute/plan-brief.md:21`).

**Match list entry (Match)** (evidence): (nieobecny) → listed (z `FirstMatchedAt`) → re-scored (wielokrotnie) → [usunięty tylko przez usunięcie konta]. "Once a candidate appears in a user's match list, they are never removed by a later recompute — only their score updates." (`prd.md:64`); "No removal of list entries for any reason other than account deletion (FK cascade); a candidate who later becomes ineligible keeps their last score." (`ranked-match-list/plan.md:36`). Kto porusza: recompute użytkownika A **albo** recompute drugiej strony przez mirror — "With mirroring, a user's list can grow from others' recomputes without their own action." (`ranked-match-list/plan-brief.md:59`). Brak: funkcji usuwania konta (unknown — `first-message-to-friend/plan-brief.md:79`).

**Recompute state of a user** (evidence): computed → pending (write stamp `MatchesRequestedAt`) → recompute running → computed (forward-only `MatchesComputedAt = start`), lub pozostaje pending gdy write przyszedł w trakcie. "A write arriving mid-recompute has `RequestedAt > start`, so the user stays pending" (`async-match-recompute/plan.md:46`); "A recompute that returns `ProfileIncomplete`/`NotFound` stamps nothing." (`:52`). Odzyskanie po restarcie: status self-heal (`async-match-recompute/plan-brief.md:26`), później startup sweep (`refactor-opportunities/plan-brief.md:39`). Druga strona mirrora nie jest oznaczana pending (`async-match-recompute/plan.md:38`).

**Friendship** (evidence, częściowy): (brak) → friend (one-sided). "Unfriend | Out of scope | Add-only, like matches" (`first-message-to-friend/plan-brief.md:30`). Warunek: kandydat na liście dopasowań dodającego — "only candidates actually on the user's match list may be friended" (`roadmap.md:184`). Brak: unfriend, mutual acceptance (non-goal `roadmap.md:227`).

**Message** (evidence, częściowy): sent → stored → read on request. Brak edycji/usuwania: "Out of scope: unfriend, mutual acceptance, realtime and unread counts, paging past 100, a Conversations table, groups, editing." (`first-message-to-friend/plan-brief.md:49`). Warunek wysłania: pair gate + "Body 1–2000 chars (trimmed)" (`:31`).

**User account** (partial): register → logged in → logged out (`roadmap.md:98`). Brak weryfikacji email (`prd.md:57`, `roadmap.md:226`); usunięcia konta brak jako funkcji (inference z `first-message-to-friend/plan-brief.md:79`).

## Rules

| # | rule (quoted) | binds | scope | source |
|---|---|---|---|---|
| R1 | "A user's exact location is never shown to other users — only city-level location is used for matching and ever surfaced." | city, coordinates | policy | `prd.md:37`; `prd.md:76`; "No API response ever contains coordinates or population" `set-home-city/plan-brief.md:59` |
| R2 | "Messages are visible only between two users who have matched and been added as friends — never leaked to unmatched users." | message, match, friend | policy | `prd.md:38`; "nobody outside that pair can read it" `roadmap.md:189` |
| R3 | "Unauthenticated visitors cannot reach any matching, profile, or messaging functionality — login is required before any gated route." | user, visitor | policy | `prd.md:90` |
| R4 | "Login credentials are never stored or transmitted in plain text." | user | policy | `prd.md:75` |
| R5 | "selected from a movie catalog (not free text)" | watched movie, watchlist, movie catalog | entity | `prd.md:58` |
| R6 | Skala oceny "Integers 1–10" | rating | entity (value) | `rate-watched-movies/plan-brief.md:21` |
| R7 | "Duplicate add | 409 + message" (ten sam film dwukrotnie na liście obejrzanych) oraz "Duplicate add | 409, as in S-02" dla watchlisty | watched movie, watchlist | entity | `rate-watched-movies/plan-brief.md:25`; `want-to-watch-list/plan-brief.md:24` |
| R8 | "Users never see or change each other's ratings" / "Users never see or change each other's lists" | watched movie, watchlist, user | policy | `rate-watched-movies/plan-brief.md:60`; `want-to-watch-list/plan-brief.md:57` |
| R9 | Mark watched jest atomowe: "adds the rating and removes the entry in one transaction"; "Entry never lost on a failed move" | watchlist, watched movie, rating | entity | `want-to-watch-list/plan-brief.md:22-23` |
| R10 | "city is selected from a seeded lookup table with coordinates, not free text"; "MVP scoped to Poland only" | city | entity | `prd.md:63`, `prd.md:62`, `prd.md:95` |
| R11 | City i display name: "can be changed (not cleared)" | city, display name, profile | entity | `set-home-city/plan-brief.md:15`; `ranked-match-list/plan.md:39` |
| R12 | "Once a candidate appears in a user's match list, they are never removed by a later recompute — only their score updates." | match list, candidate, recompute | entity | `prd.md:64`; `prd.md:86`; "Never issue a `DELETE` on `Matches` from application code." `ranked-match-list/plan.md:66` |
| R13 | "the score approaches but never reaches zero at any distance — so no candidate is ever fully excluded by location alone" | proximity, score | policy (business rule) | `prd.md:84`; `prd.md:65` |
| R14 | "Match ranking returns more than one candidate when more than one exists" | match list | entity | `prd.md:49`; `prd.md:34` |
| R15 | "If no strong matches exist, the closest available candidates are shown instead of an empty result" | fallback, strong match | entity | `prd.md:50`; doprecyzowanie "If A's list would still have fewer than **5** entries, add the closest not-yet-listed, non-strong eligible users" `ranked-match-list/plan.md:60` |
| R16 | "Add up to **20** strong, not-yet-listed candidates, highest score first." | strong match, match list | entity | `ranked-match-list/plan.md:59` |
| R17 | "City and display name required on both sides"; "A must have a city and a display name, otherwise `ProfileIncomplete` (409) and nothing is written." | eligibility, profile | entity | `ranked-match-list/plan-brief.md:26`; `ranked-match-list/plan.md:56` |
| R18 | "Every input is symmetric, so score(A, B) = score(B, A)." + mirror X → A "with the same score and counts" | score, mirror, match | entity (pair) | `ranked-match-list/plan.md:51`, `:61` |
| R19 | "Order of the list: score desc, then `FirstMatchedAt` asc, then candidate id." | match list | entity | `ranked-match-list/plan.md:62` |
| R20 | "a candidate who later becomes ineligible keeps their last score" ; "ineligible X keep their last score" | match, eligibility | entity | `ranked-match-list/plan.md:36`, `:58` |
| R21 | "it carries the rule that the user's match results must reflect their current movie data, so each such write triggers a recompute" ; "(1) it happens asynchronously — the write responds without waiting" | recompute, watched movie, watchlist | policy | `prd.md:86` |
| R22 | "the updated match list becomes visible to the user within roughly 10 seconds of the write" | recompute, match list | policy (NFR) | `prd.md:74` |
| R23 | "Viewing the match list returns a result within a user-perceived instant (< 2s typical)" | match list | policy (NFR) | `prd.md:73` |
| R24 | "error outcomes (400/404/409) trigger nothing" — tylko udany zapis wyzwala recompute | recompute | entity | `async-match-recompute/plan.md:113` |
| R25 | `MatchesComputedAt` "must use the time captured *before* the recompute reads data, and must be a forward-only `UPDATE`" | pending, recompute | entity | `async-match-recompute/plan.md:52` |
| R26 | "every successful write is guaranteed to reach the user's match list" (cel); "A successful write can no longer lose its recompute: not on a crash between statements, not on a rollback, and not in a race with a running recompute." | recompute, pending | policy | `refactor-opportunities/plan-brief.md:28`, `:98` |
| R27 | "After a deploy or restart, pending users are recomputed with no action from them." | pending, recovery sweep | policy | `refactor-opportunities/plan-brief.md:99` |
| R28 | Friend tylko z listy dopasowań: "only candidates actually on the user's match list may be friended"; "404 when `userId` is not on the caller's match list (this covers unknown ids and self)" | friend, match list | entity | `roadmap.md:184`; `first-message-to-friend/plan.md:132` |
| R29 | Pair gate: "`Matches(me, other)` exists AND (`Friendships(me, other)` OR `Friendships(other, me)`)"; "A stranger, an unmatched user, or a matched user with no friendship in either direction gets 404 on both reading and sending." | message, match, friend | entity (pair) | `first-message-to-friend/plan.md:52`, `:43` |
| R30 | "Gate before validation on POST" — 400 dopiero po przejściu bramki | message | policy (privacy) | `first-message-to-friend/plan.md:55` |
| R31 | "Body 1–2000 chars (trimmed); latest 100 messages, oldest first" | message | entity | `first-message-to-friend/plan-brief.md:31` |
| R32 | Odpowiedzi o innym użytkowniku: "only display name, city and score"; "never show emails" | display name, user | policy | `test-plan.md:53`; `ranked-match-list/plan-brief.md:29` |
| R33 | "Identify the current user by `ClaimTypes.NameIdentifier` ... Email is for display only." | user | policy (engineering) | `lessons.md:16` |
| R34 | "recompute is triggered only by a user's own movie-list writes, not a scheduled batch job" | recompute | policy | `prd.md:97` (patrz Conflicts C1) |

## Multiple meanings

- **match** — (a) wpis na liście danego użytkownika: "a running, append-only list of candidates" `prd.md:64`, "a ranked list of people they've ever matched with" `prd.md:82`; (b) symetryczna relacja pary: "two users who have matched" `prd.md:38`, "anyone on the user's matched list" `prd.md:52`. Dokumenty same to nazywają: "Whether a match is a **symmetric pair** (the mirror as an invariant) or a **per-user list entry** (the gate must choose a direction) is a business-concept question." `refactor-opportunities/research.md:222` (oraz `:219-221`). (c) operacja "request a match" `prd.md:45` — "match" jako akcja wyszukania. Evidence.
- **match list jako lista kontroli dostępu** — "the match list is effectively an access-control list for friends and messaging" `match-flow-analysis/research.md:317`. Lista pełni dwie role: ranking (matching) i uprawnienie (friends/messaging). Inference: granica między kontekstem matching a social/messaging.
- **friend** — kierunkowe: `/friends` pokazuje osobno "Znajomi" i "Dodali Cię do znajomych" (`first-message-to-friend/plan-brief.md:21`); `IsFriend` "the caller's own direction only" (`first-message-to-friend/plan.md:164`), a dla rozmowy "A friendship in either direction opens the pair" (`plan-brief.md:29`). To samo słowo = relacja jednostronna (friends list) i dwustronna (dostęp do rozmowy). Evidence.
- **city** — w PRD obejmuje "cities/counties/voivodeships" (`prd.md:62`), w slice tylko "Localities only" (`set-home-city/plan-brief.md:23`), z polityką "All towns with city rights **plus** any other settlement ≥ 10,000 inhabitants" (`:22`); w US-01 "city" to też kryterium rankingu ("ordered by ... and city" `prd.md:46`), choć reguła to proximity decay (`prd.md:84`). Evidence.
- **highly-rated / favorite** — synonimy: PRD "highly-rated" (`prd.md:64`), plany "favorite" (`ranked-match-list/plan.md:48`), copy "shared favorite movies" (`ranked-match-list/plan-brief.md:7`); research pisze "favourites" (`match-flow-analysis/research.md:59`). Ta sama rzecz, trzy pisownie. Evidence.
- **watched** — stan filmu na liście obejrzanych ("watched movie" `prd.md:58`) i operacja "Obejrzałem"/mark watched na watchliście (`want-to-watch-list/plan-brief.md:22`). Evidence.
- **score** — "compatibility score" (`prd.md:80`, ciągły, niezdefiniowany zakres) vs "score 0–100" wyświetlany, "the stored score rounded to an integer" (`ranked-match-list/plan.md:164`). Evidence.

## Conflicting statements

| # | older | newer | note |
|---|---|---|---|
| C1 | "recompute is triggered only by a user's own movie-list writes" `prd.md:97` (2026-09-16); "any change to the list triggers the same asynchronous recompute" `prd.md:60` | "Triggers | 6 movie writes + city + display name" `async-match-recompute/plan-brief.md:21` (2026-11-03); dodatkowo lista rośnie z cudzych recompute'ów: "a user's list can grow from others' recomputes without their own action" `ranked-match-list/plan-brief.md:59` | Nowsze rozszerza wyzwalacze poza "movie-list writes"; PRD nie zaktualizowany. |
| C2 | "request a match" / "on-demand match" `prd.md:31,45`, `shape-notes.md:74`; S-05: "recompute on `POST` (\"Szukaj dopasowań\")" `ranked-match-list/plan-brief.md:27` | "Button | Removed from UI; `POST /recompute` kept for scripts/tests" `async-match-recompute/plan-brief.md:27` | Operacja "request a match" zniknęła z UI; dopasowania są automatyczne. |
| C3 | "selected from a predefined list of Polish cities/counties/voivodeships" `prd.md:62` | "Selectable levels | Localities only (no counties/voivodeships)" `set-home-city/plan-brief.md:23` (2026-11-03) | Zawężenie modelu lokalizacji. |
| C4 | Guardrail: "visible only between two users who have matched and been added as friends" `prd.md:38`; FR-007 "send a message to a friend" `prd.md:68` | Acceptance: "Messaging is possible with anyone on the user's matched list — MVP does not require mutual friend acceptance" `prd.md:52`; resolucja `prd.md:67`; ostatecznie: "A friendship in either direction opens the pair; both read and send" `first-message-to-friend/plan-brief.md:29` (2026-11-03) | Trzy różne warunki w jednym PRD; plan wybrał "match + friendship w dowolnym kierunku" — odbiorca może pisać bez dodania nadawcy. |
| C5 | Fallback tylko gdy "no strong matches exist" `prd.md:50`, `prd.md:64` | "Up to 20 new strong (≥ 1 shared movie); top up with closest users to 5" `ranked-match-list/plan-brief.md:25` | Top-up działa też gdy są strong matches, ale <5; doprecyzowanie, nie odwrócenie. |
| C6 | "never removed by a later recompute" `prd.md:64`; "whose presence on the list never disappears" `prd.md:82` | "Append-only | `ON CONFLICT` upserts; rows only vanish on account deletion" `ranked-match-list/plan-brief.md:31` | Wyjątek (kaskada przy usunięciu konta) nieobecny w PRD. |
| C7 | Recovery: "Status check re-enqueues a pending user missing from the local queue" `async-match-recompute/plan-brief.md:26`; pytanie `roadmap.md:171` | "**Answered (2026-11-30):** not enough on its own ... startup recovery sweep" `roadmap.md:171`; `refactor-opportunities/plan-brief.md:50` | Nowsza decyzja dodaje sweep. |
| C8 | `hard_deadline: 2026-11-04` `prd.md:14` | "no longer reflects the working target (2026-12-06)" `roadmap.md:215` | Nie-domenowe; odnotowane. |
| C9 | FR-001 "email + password / OAuth" `prd.md:56` | "OAuth sign-in — Why parked" `roadmap.md:225` | OAuth odłożony. |
| C10 | "selected from a movie table in the database" `shape-notes.md:101` | "selected from a movie catalog" `prd.md:58` | Ten sam koncept, PRD (nowszy) mówi "catalog". |

## Unknowns

- Czy match to symetryczna para czy wpis listy per user — otwarte pytanie produktowe: "[U] Whether a match is a symmetric pair or a per-user list (C6), for the DDD notes." `refactor-opportunities/research.md:338`.
- Czy druga strona mirrora może nie widzieć odświeżenia do reloadu: "[U] Is \"the other user's open list doesn't refresh until they reload\" acceptable product behaviour" `match-flow-analysis/research.md:337`.
- Usunięcie konta: brak funkcji; "[U] Will an account-deletion feature (not built) need to re-stamp the users who had the deleted user on their list?" `match-flow-analysis/research.md:338`; wiadomości znikają kaskadowo `first-message-to-friend/plan-brief.md:79`.
- Czy film obecny na obu listach liczy się podwójnie: "S-05 must decide whether that counts twice in scoring" `want-to-watch-list/plan-brief.md:51` — w przeczytanych fragmentach planu S-05 nie znalazłem odpowiedzi (szukano grep "favorite|strong|score" w `ranked-match-list/plan.md`). Unknown.
- PRD nie definiuje "highly-rated", "strong match", skali oceny ani wag — zdefiniowane dopiero w planach (`roadmap.md:118`, `:157`). PRD nie zaktualizowany (evidence: brak tych liczb w `prd.md`, przeczytany w całości).
- Brak w dokumentach słowa dla roli "pary" (pair/conversation) w PRD — "conversation" pojawia się tylko w roadmapie/planach (`roadmap.md:189`, `first-message-to-friend/plan-brief.md:35`).
- Nie przeczytano: reviews w archiwum, plany testów/CI, `refactor-opportunities/plan.md` w całości — mogą zawierać doprecyzowania reguł (scope ograniczony budżetem).

Commands run:
- `cat -n` na `prd.md`, `shape-notes.md`, `roadmap.md`, `lessons.md`, `tech-stack.md`, plan-briefach archiwum, `refactor-opportunities/{change,plan-brief}.md`, `match-flow-analysis/change.md`
- `find context/archive context/changes -type f | xargs wc -l`
- `grep -n` (reguły/terminy) w `ranked-match-list/plan.md`, `async-match-recompute/plan.md`, `first-message-to-friend/{plan,research}.md`, `refactor-opportunities/{research,plan}.md`, `test-plan.md`, `match-flow-analysis/research.md`
- `awk` zakresów linii w `match-flow-analysis/research.md`, `refactor-opportunities/research.md`, `test-plan.md`, planach archiwum
- `head -c` na `Data/Seed/cities.json`, `Data/Seed/movies.json`
