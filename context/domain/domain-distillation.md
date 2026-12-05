---
artifact: domain-distillation
created: 2026-11-30
repo_root: C:\Users\sebas\przeprogramowani
code_scope: .
head: 73a11d7
dirty: context/changes/refactor-opportunities/plan.md, context/certification/ (untracked), context/domain/ (this run)
path_alias: none
documents: 2 requirements, 15 narrative (11 read), 3 reference, 6 engineering
previous: none
evidence: context/domain/evidence/
glossary: context/domain/glossary.md
---

# Domain distillation: MovieDate

## Summary

MovieDate łączy ludzi na podstawie gustu filmowego. Użytkownik buduje profil gustu (obejrzane filmy z oceną, lista „do obejrzenia”) i ustawia miasto. Z tego system sam liczy listę dopasowań z wynikiem 0–100, a z osobą z tej listy można się zaprzyjaźnić i do niej napisać.

**Core** to subdomena *Matching*, czyli lista dopasowań, wynik (gust + bliskość) i jej przeliczanie. Wszystkie 22 terminy Core i Supporting mają swoje miejsce w kodzie, żadnego nie brakuje. Pięć z nich istnieje jednak tylko jako koncepcja ukryta, bez własnego typu: ulubiony film, para dopasowania (lustro), lista dopasowań, rozmowa i kompletny profil.

Najmocniejszy rozjazd jest pojęciowy: **„match” znaczy w dokumentach dwie rzeczy.** Raz to wpis na liście jednego użytkownika, raz symetryczna para. Kod realizuje parę dwoma lustrzanymi wierszami, a bramka rozmowy sprawdza tylko jeden kierunek (D-01, B-01). **Rozstrzygnięte 2026-11-30 (Q-01): match to symetryczna para**, a lista dopasowań to tylko widok par jednej osoby. Zostaje luka w kodzie: niezmiennik pary nie ma strażnika.

**#1** to agregat *para dopasowania*. Od niezmiennika lustra zależy guardrail prywatności wiadomości, a tego niezmiennika pilnuje tylko jedno zdanie SQL w aplikacji (R-05, R-11).

Kod jest w dużej mierze zgodny z najnowszymi decyzjami. Za to PRD w sześciu miejscach jest nieaktualny (patrz *Stale documents*).

Rozjazdy według strony do naprawy: **code 6 / docs 3 / decision 0** (po decyzjach Q-01..Q-06; D-08 i D-09 doszły z decyzji i ze sprawdzenia Q-05). Otwartych pytań: **0** z 6.

## Changes since the previous run

Brak poprzedniego raportu.

## Ubiquitous language

| id | term | kind | definition (quoted) | source | in code (path:line) or **missing in code** | other names in code |
|---|---|---|---|---|---|---|
| T-01 | match list | entity (implicit) | "a running, append-only list of candidates scored on shared highly-rated movies, shared watchlist movies, and geographic proximity" | `context/foundation/prd.md:64` | zbiór wierszy `Matches` po `UserId`; "append-only, mirrored match list" `Services/MatchService.cs:31` (brak typu listy) | „Dopasowania” (UI `ClientApp/src/app/app.routes.ts:27`) |
| T-02 | match | entity / relation | "One entry on a user's append-only match list" (kod); PRD też "two users who have matched" | `prd.md:64`, `prd.md:38` | `Match` `Data/Match.cs:4-7`; tabela `Matches` `Data/AppDbContext.cs:99` | „Dopasowanie” (UI), `MatchResponse` |
| T-03 | candidate | role | "a growing, append-only list of candidate users, each with a composite compatibility score" | `prd.md:82` | `Match.CandidateId` `Data/Match.cs:11`; `ScoredCandidate` `Services/MatchService.cs:383` | `UserId` w `MatchResponse` (`Contracts/MatchResponse.cs:10`), `match` w UI |
| T-04 | compatibility score | measure | "Score = `50·t + 50·p`, range (0, 100]" | `context/archive/2026-11-03-ranked-match-list/plan.md:51`; `prd.md:80` | `MatchScoringService.Score` `Services/MatchScoringService.cs:55-56`; `Match.Score` `Data/Match.cs:13` | „Dopasowanie N na 100” (UI `matches.component.html:70`) |
| T-05 | taste | measure | "Taste `t = r / (r + 4)` with `r = 2H + W`" | `ranked-match-list/plan.md:49` | `MatchScoringService.Taste` `Services/MatchScoringService.cs:48-52` | — |
| T-06 | proximity | measure | "the score approaches but never reaches zero at any distance" | `prd.md:84` | `MatchScoringService.Proximity` `Services/MatchScoringService.cs:44-45`; `DistanceKm` `:32` | odległość (nigdy niezapisywana) |
| T-07 | favorite (highly-rated movie) | value (implicit) | "Favorite = a movie the user rated **≥ 7**." | `ranked-match-list/plan.md:48`; PRD "highly-rated" `prd.md:64` | `FavoriteThreshold = 7` `Services/MatchScoringService.cs:14-15` (tylko próg, bez typu) | `SharedFavorites`, „Wspólne ulubione” (UI) |
| T-08 | strong candidate | state | "**Strong** candidate = `H + W ≥ 1`." | `ranked-match-list/plan.md:52` | `MatchScoringService.IsStrong` `Services/MatchScoringService.cs:58-59`; `ScoredCandidate.IsStrong` `Services/MatchService.cs:384` | — |
| T-09 | fallback / top-up | policy | "the closest available candidates are shown instead of an empty result" | `prd.md:50`; "top up with closest users to 5" `ranked-match-list/plan-brief.md:25` | `MinListSize = 5` `Services/MatchService.cs:42`; `MaxNewStrongCandidates = 20` `:39` | — |
| T-10 | eligibility / profile complete | policy (implicit) | "Eligible candidates = every other user with a city and a display name." | `ranked-match-list/plan.md:57`; `async-match-recompute/plan.md:48` | `MatchOutcome.ProfileIncomplete` `Services/MatchService.cs:12-13`; predykat powtórzony w `Services/MatchPending.cs:15`, `Services/MatchService.cs:60,120,216`, `Services/FriendsService.cs:101`, `Services/ConversationService.cs:53` | `ProfileComplete`, `profile_incomplete`, „eligible” |
| T-11 | mirror (match pair) | policy / relation (implicit) | "For every row `A → X` written or re-scored, upsert the mirror `X → A` with the same score and counts" | `ranked-match-list/plan.md:61` | `UpsertMirroredAsync` `Services/MatchService.cs:297-305` (brak typu pary) | — |
| T-12 | recompute | operation | "Adding, editing, or removing a watched movie triggers an asynchronous recompute of that user's match results" | `prd.md:58` | `MatchService.RecomputeAsync` `Services/MatchService.cs:137`; `MatchRecomputeWorker` `Services/MatchRecomputeWorker.cs:11` | „aktualizacja dopasowań” (UI) |
| T-13 | pending | state | "Pending = profile complete and (`ComputedAt` null or `RequestedAt > ComputedAt`)." | `async-match-recompute/plan-brief.md:37` | `MatchPending.IsPending` `Services/MatchPending.cs:14-17`; `MatchesRequestedAt`/`MatchesComputedAt` `Data/AppUser.cs:19,25` | stamp, request, „Trwa aktualizacja dopasowań…” |
| T-14 | recovery sweep / self-heal | operation | "a startup recovery sweep ... re-enqueues every DB-pending user once per process start" | `context/foundation/roadmap.md:171` | `MatchRecoverySweep` `Services/MatchRecoverySweep.cs:14`; self-heal `Endpoints/MatchesEndpoints.cs:57-60` | — |
| T-15 | watched movie | entity | "User can add, edit, or remove a watched movie and its rating, selected from a movie catalog (not free text)." | `prd.md:58` | `WatchedMovie` `Data/WatchedMovie.cs:4`; `/api/watched` `Endpoints/WatchedMoviesEndpoints.cs:11` | ratings, movies, „Obejrzane filmy” |
| T-16 | rating | value | "Integers 1–10" | `archive/2026-11-02-rate-watched-movies/plan-brief.md:21` | `WatchedMovie.Rating`, `MinRating`/`MaxRating` `Data/WatchedMovie.cs:6-15` | „Ocena” |
| T-17 | want-to-watch list (watchlist) | entity | "User can add or remove a movie on their \"want to watch\" list" | `prd.md:60` | `WatchlistItem` `Data/WatchlistItem.cs:3-4`; `/api/watchlist` `Endpoints/WatchlistEndpoints.cs:12` | „Do obejrzenia”, `SharedWatchlist` |
| T-18 | mark watched | operation | "adds the rating and removes the entry in one transaction" | `archive/2026-11-03-want-to-watch-list/plan-brief.md:22` | `WatchlistService.MarkWatchedAsync` `Services/WatchlistService.cs:104`; `POST /{movieId:int}/watched` `Endpoints/WatchlistEndpoints.cs:78` | „Obejrzałem” |
| T-19 | movie catalog | entity (reference) | "movies come from a local seeded catalog with IDs" | `prd.md:94` | `Movie` `Data/Movie.cs:3-4`; `MovieCatalogSeeder` `Data/MovieCatalogSeeder.cs:18` | — |
| T-20 | city (home city) | entity (reference) + attribute | "selected from a predefined list of Polish cities ... with associated geographic coordinates" | `prd.md:62`; "Localities only" `set-home-city/plan-brief.md:23` | `City` `Data/City.cs:7`; `AppUser.CityId`; `SetCityAsync` `Services/ProfileService.cs:49` | „Twoje miasto” |
| T-21 | display name | value | "`/profile` lets the user set a display name (1–40 chars)" | `ranked-match-list/plan.md:17` | `AppUser.DisplayName`, `DisplayNameMaxLength = 40` `Data/AppUser.cs:8,11` | „Twoja nazwa” |
| T-22 | friend | relation | "User can add a matched candidate as a friend; on MVP this is one-sided" | `prd.md:66` | `Friendship` "One-sided friendship" `Data/Friendship.cs:4-7`; `FriendsService.AddAsync` `Services/FriendsService.cs:41` | `FriendResponse` także dla „dodali mnie” i rozmówcy (B-02) |
| T-23 | message | entity | "User can send a message to a friend and view the stored message history with them." | `prd.md:68` | `Message` `Data/Message.cs:7-19`; `ConversationService.SendAsync` `Services/ConversationService.cs:87` | „Wiadomość”, „Napisz” |
| T-24 | conversation / pair gate | policy (implicit entity) | "**Pair gate** = `Matches(me, other)` exists AND (`Friendships(me, other)` OR `Friendships(other, me)`)." | `archive/2026-11-03-first-message-to-friend/plan.md:52` | `ConversationService.CanTalkAsync` `Services/ConversationService.cs:36-41` (brak encji rozmowy) | `/api/conversations` vs SPA `friends/:userId` |
| T-25 | city-level location / coordinates | policy / value | "only city-level location is used for matching and ever surfaced" | `prd.md:37` | `City.Latitude/Longitude` `Data/City.cs:21-27`; `CityResponse(Id, Name, Voivodeship)` `Contracts/CityResponse.cs:4` | — |

Tabela obejmuje 25 terminów z 54 w `1-docs-language.md`. Pominięte to: terminy Generic (user, unauthenticated visitor, register/log in), tezy („movie to watch together”, „film/cinema fans”, „north star”), non-goals (moderation, mutual acceptance) i terminy pomocnicze (demo accounts). Liczba terminów Core i Supporting bez pokrycia w kodzie wynosi **0**. Pięć koncepcji jest ukrytych (bez własnego typu): T-01, T-07, T-10, T-11, T-24.

Słowo z tezy „movie to watch together” (`prd.md:61`) nie ma nazwy w kodzie. Realizuje je licznik `SharedWatchlist` (`Data/Match.cs`). Ta teza jest wymieniona, ale nie liczona.

**Koncepcje tylko w kodzie:**
- `ConcurrencyStamp` rotowany przy zapisie profilu (`Services/ProfileService.cs:69-70`). Przeszukano dokumenty: brak.
- `MaxSharedTitles = 5`, czyli obcięcie listy wspólnych tytułów (`Services/MatchService.cs:45`). Nie ma tego w przeczytanej próbce dokumentów.
- `MaxMessages = 100` (`Services/ConversationService.cs:34`). Jest w dokumentach („latest 100 messages” `first-message-to-friend/plan-brief.md:31`).
- Debounce `QuietPeriod`/`MaxDelay` (`Services/MatchRecomputeQueue.cs:11,14`). Jest w dokumentach (`async-match-recompute/plan-brief.md:22`).

## Multiple meanings and context boundaries

| id | word | meaning A (context, source) | meaning B (context, source) | suggested names |
|---|---|---|---|---|
| B-01 | match | wpis na liście jednego użytkownika, *Matching*: "a running, append-only list of candidates" `prd.md:64`; kod `Data/Match.cs:4-7` | symetryczna para i uprawnienie do kontaktu, *Social*: "two users who have matched" `prd.md:38`; "the match list is effectively an access-control list for friends and messaging" `context/changes/match-flow-analysis/research.md:317` | *match entry* (Matching) / *match pair* (Social) |
| B-02 | friend | relacja jednostronna utworzona przez dodającego, lista „Znajomi”: "One-sided friendship" `Data/Friendship.cs:4` | każdy, z kim wolno rozmawiać, w tym ktoś, kto tylko mnie dodał: "A friend (or someone who added the caller)" `Contracts/FriendResponse.cs:3`; `ConversationResponse(FriendResponse With, …)` `Contracts/ConversationResponse.cs:4` | *friend* / *contact* lub *conversation partner* |
| B-03 | Dopasowanie (UI) | tytuł listy: `<h1>Dopasowania</h1>` `ClientApp/src/app/matches/matches.component.html:2` | etykieta wyniku: `'Dopasowanie ' + match.score + ' na 100'` `matches.component.html:70` | „Dopasowania” / „Zgodność” |
| B-04 | recompute | przeliczenie w tle po debounce (`Services/MatchRecomputeWorker.cs:26`) | synchroniczne `POST /api/matches/recompute` (`Endpoints/MatchesEndpoints.cs:66`), dawniej akcja „request a match” `prd.md:45` | *background recompute* / *on-demand recompute* |
| B-05 | watched | stan: film na liście obejrzanych (`prd.md:58`, `Data/WatchedMovie.cs:4`) | operacja „Obejrzałem” przenosząca z watchlisty (`Services/WatchlistService.cs:104`) | *watched movie* / *mark watched* |
| B-06 | `UserId` | właściciel wiersza (`Data/Match.cs:9`, `Data/Friendship.cs:9`) | kandydat, znajomy lub rozmówca w kontraktach (`Contracts/MatchResponse.cs:10`, `Contracts/FriendResponse.cs:4`, `Endpoints/ConversationsEndpoints.cs:26`) | `CandidateId`, `FriendId`, `OtherUserId` w kontraktach |

## Subdomains

| subdomain | class | concepts | why |
|---|---|---|---|
| Matching | **Core** | T-01..T-14 | "movie taste … is a stronger predictor of compatibility than a curated photo set" `prd.md:22`; "The match request returns more than one ranked candidate" `prd.md:34`. To jest powód istnienia produktu. |
| Movie taste profile | Supporting | T-15..T-19 | Wejście dla Core ("what someone has watched, rated highly, and wants to watch" `prd.md:22`). Sam katalog i oceny to zwykły CRUD. |
| Location | Supporting | T-20, T-25 | Proximity to połowa wyniku (`ranked-match-list/plan.md:51`). Polska lista miast i reguła poziomu miasta są specyficzne dla produktu. |
| Social & messaging | Supporting | T-22..T-24, display name (T-21) | Potrzebne do primary success ("add a matched user as a friend, and exchange at least one message" `prd.md:31`) i do north star (`roadmap.md:36`), ale sama wymiana wiadomości jest rozwiązana prosto i generycznie. Specyficzna jest bramka zależna od dopasowania. |
| Identity & access | Generic | user, register/log in, session | ASP.NET Core Identity, cookie auth (`Endpoints/AuthEndpoints.cs:70`). Tak samo jak wszędzie. |

## Invariants and policies

### Para dopasowania i lista dopasowań (agregat, Core)

| id | candidate | invariant (quoted) | source | status | guarded at | gap |
|---|---|---|---|---|---|---|
| R-01 | lista dopasowań | "Once a candidate appears in a user's match list, they are never removed by a later recompute — only their score updates." | `prd.md:64` | enforced | hard (app): "Rows are only ever inserted or re-scored here — never deleted" `Services/MatchService.cs:31-33`; upsert `:322-326` | DB nie blokuje `DELETE` na `Matches`. Wyjątek: kaskada przy usunięciu konta (`Data/AppDbContext.cs:101-110`), opisana tylko w planie |
| R-02 | para | "Every input is symmetric, so score(A, B) = score(B, A)." | `ranked-match-list/plan.md:51` | enforced | hard (app): wzór `Services/MatchScoringService.cs:4-5,55-56` | — |
| R-03 | para | "upsert the mirror `X → A` with the same score and counts" | `ranked-match-list/plan.md:61` | enforced | hard (app): jedno zdanie SQL dla obu kierunków `Services/MatchService.cs:297-328` | brak ograniczenia DB, które wymusza istnienie lustra; para nie ma typu (T-11) |
| R-04 | lista | "Add up to **20** strong, not-yet-listed candidates"; top-up do 5 | `ranked-match-list/plan.md:59-60` | enforced | hard (app): `Services/MatchService.cs:39,42,256-273` | — |
| R-05 | lista | "the score approaches but never reaches zero at any distance" | `prd.md:84` | enforced | hard (app): `Services/MatchScoringService.cs:44-45` | — |
| R-06 | lista | "Order of the list: score desc, then `FirstMatchedAt` asc, then candidate id." | `ranked-match-list/plan.md:62` | enforced | hard (app): `Services/MatchService.cs:73-75` | — |
| R-07 | kwalifikacja | "Eligible candidates = every other user with a city and a display name." | `ranked-match-list/plan.md:57` | enforced | hard (app): `Services/MatchService.cs:184-204,216`; `Services/MatchPending.cs:15` | DB dopuszcza null; predykat skopiowany w ~8 miejscach (T-10) |

### Przeliczanie i stan pending (Core)

| id | candidate | invariant (quoted) | source | status | guarded at | gap |
|---|---|---|---|---|---|---|
| R-08 | recompute | "it happens asynchronously — the write responds without waiting" | `prd.md:86` | enforced | hard (app): stamp w transakcji, enqueue po commit `Services/MatchRecomputeTrigger.cs:25-43` | — |
| R-09 | recompute | "A successful write can no longer lose its recompute: not on a crash between statements, not on a rollback, and not in a race with a running recompute." | `context/changes/refactor-opportunities/plan-brief.md:98` | enforced | hard (app): blokada wiersza + zegar DB `Services/UserRowLockExtensions.cs:24-29`; forward-only `Services/MatchService.cs:283-285`; sweep `Services/MatchRecoverySweep.cs:28-37` | kolejka w pamięci, per maszyna (świadome, leczone przez sweep i `/status`) |
| R-10 | recompute | "the updated match list becomes visible to the user within roughly 10 seconds of the write" | `prd.md:74` | declared | tylko konfiguracja debounce 2 s / 5 s (`appsettings.json`, `Services/MatchRecomputeQueue.cs:11,14`) | nic nie mierzy ani nie pilnuje 10 s. Zakres doprecyzowany decyzją Q-02 (2026-11-30): ~10 s dotyczy osoby, która zapisała, a druga strona pary widzi zmianę przy następnym otwarciu listy (`async-match-recompute/plan.md:38`) |

### Dostęp do rozmowy i znajomości (Supporting, polityka prywatności)

| id | candidate | invariant (quoted) | source | status | guarded at | gap |
|---|---|---|---|---|---|---|
| R-11 | pair gate | "**Pair gate** = `Matches(me, other)` exists AND (`Friendships(me, other)` OR `Friendships(other, me)`)." | `first-message-to-friend/plan.md:52` | enforced | hard (app): `CanTalkAsync` `Services/ConversationService.cs:36-41` na obu ścieżkach (GET, POST), sprawdzane przed walidacją | DB nie wiąże `Messages` z `Matches`/`Friendships`; bramka sprawdza tylko kierunek `caller → other`, więc poprawność zależy od R-03 |
| R-12 | znajomość | "only candidates actually on the user's match list may be friended" | `roadmap.md:184` | enforced | hard (app): `MatchedCandidates` `Services/FriendsService.cs:98-102` | DB nie wiąże `Friendships` z `Matches` |
| R-13 | prywatność | "A user's exact location is never shown to other users — only city-level location is used for matching and ever surfaced." | `prd.md:37` | enforced | hard (app): projekcje `Services/MatchService.cs:63-72`, `Services/FriendsService.cs:38-39`, `Contracts/CityResponse.cs:4` | strażnikiem jest kształt kontraktu, nie ma testu ani reguły |
| R-14 | prywatność | "never show emails"; tylko "display name, city and score" | `ranked-match-list/plan-brief.md:29`; `test-plan.md:53` | enforced | hard (app): te same projekcje | jw. |
| R-15 | wiadomość | "Body 1–2000 chars (trimmed); latest 100 messages, oldest first" | `first-message-to-friend/plan-brief.md:31` | enforced | hard (app): `Services/ConversationService.cs:95-99,34`; DB tylko max | DB przyjmie pusty string |

### Profil gustu (Supporting)

| id | candidate | invariant (quoted) | source | status | guarded at | gap |
|---|---|---|---|---|---|---|
| R-16 | ocena | "Integers 1–10" | `rate-watched-movies/plan-brief.md:21` | enforced | hard (data): `CK_WatchedMovies_Rating` `Data/AppDbContext.cs:75-77` | — |
| R-17 | obejrzane | "Duplicate add \| 409 + message" | `rate-watched-movies/plan-brief.md:25` | enforced | hard (data): PK `Data/AppDbContext.cs:61` | „Obejrzałem” celowo nadpisuje ocenę (decyzja `want-to-watch-list/plan.md:255`) |
| R-18 | mark watched | "adds the rating and removes the entry in one transaction" | `want-to-watch-list/plan-brief.md:22` | enforced | hard (app): jedna transakcja `Services/WatchlistService.cs:137-169` | — |
| R-19 | profil | city i display name "can be changed (not cleared)" | `set-home-city/plan-brief.md:15`; `ranked-match-list/plan.md:39` | enforced | hard (app): brak ścieżki zapisu null `Services/ProfileService.cs:49,85`; wyścig z zapisem Identity, który nadpisuje wszystkie kolumny, zamknięty rotacją `ConcurrencyStamp` (`Services/ProfileService.cs:56-61`) | DB nullable. Q-05 rozstrzygnięte: `MapIdentityApi` nie przyjmuje tych pól, a wyścig o nie jest zabezpieczony (dotyczy tylko stempli, patrz D-09) |
| R-20 | dostęp | "Users never see or change each other's ratings" / "lists" | `rate-watched-movies/plan-brief.md:60`; `want-to-watch-list/plan-brief.md:57` | enforced | hard (app): filtry `w.UserId == userId` `Services/WatchedMoviesService.cs:47,118,136`, `Services/WatchlistService.cs:40,90` | — |

### Ekspozycje (pierwotnie nieopisane, rozstrzygnięte decyzjami Q-03 i Q-04)

| id | candidate | invariant (quoted) | source | status | guarded at | gap |
|---|---|---|---|---|---|---|
| R-21 | limity zapisu | po decyzji Q-04: "No rate limiting of messages or friend adds on MVP" | `prd.md` §Non-Goals (dopisane 2026-11-30) | enforced (świadomy brak) | grep `AddRateLimiter\|RequireRateLimiting` w `*.cs` (bez bin/obj): 0 trafień, zgodnie z decyzją | zalogowany użytkownik może bez limitu wysyłać wiadomości i dodawać znajomych, ale tylko w obrębie par z bramką (R-11, R-12) |
| R-22 | on-demand recompute | po decyzji Q-03: endpoint dostępny tylko poza produkcją | `async-match-recompute/plan-brief.md:27`; decyzja Q-03 (2026-11-30) | ignored | `RequireAuthorization()` na grupie `Endpoints/MatchesEndpoints.cs:27`; brak warunku środowiska (przeszukano `Endpoints/MatchesEndpoints.cs`, `Program.cs`) | endpoint jest dostępny dla każdego zalogowanego na produkcji, synchroniczny i z pominięciem debounce (`Endpoints/MatchesEndpoints.cs:66`), wbrew decyzji (D-08) |

**Reguły tylko w kodzie (code-only):**
- `MatchesComputedAt` tylko rośnie (`Services/MatchService.cs:283-285`). Opisane w planie (`async-match-recompute/plan.md:52`), więc to nie jest właściwie code-only.
- Katalog filmów i miast nie może zniknąć, póki jest używany: `Restrict` w `Data/AppDbContext.cs:43-47,69-73,90-94`.
- Lista „dodali mnie” pomija tych, których dodałem z powrotem (`Services/FriendsService.cs:87-90`).
- Przycinanie `DisplayName` i `Body` przed zapisem (`Services/ProfileService.cs:94`, `Services/ConversationService.cs:101`).

## Model vs code drift

| id | the documents say (newest) | the code does | evidence (path:line) | consequence | fix |
|---|---|---|---|---|---|
| D-01 | Dokumenty nie rozstrzygają, czym jest match: "Whether a match is a **symmetric pair** … or a **per-user list entry** … is a business-concept question." `context/changes/refactor-opportunities/research.md:222` | Traktuje match jako parę (dwa lustrzane wiersze), ale bramka rozmowy i dodawanie znajomego czytają tylko wiersz `caller → other` | `Services/MatchService.cs:297-305`; `Services/ConversationService.cs:36-41`; `Services/FriendsService.cs:98-102` | Guardrail prywatności (`prd.md:38`) trzyma się tylko dlatego, że lustro jest zawsze zapisywane w tym samym zdaniu. Przyszła zmiana (usuwanie konta, „unmatch”) mogłaby otworzyć lub zamknąć rozmowę jednostronnie | code — decyzja Q-01 (2026-11-30): para symetryczna; w kodzie brakuje strażnika niezmiennika „oba kierunki razem albo wcale” |
| D-02 | "the updated match list becomes visible to the user within roughly 10 seconds of the write" `prd.md:74` | Druga strona lustra nie jest oznaczana jako pending, więc nowy wpis widzi dopiero po przeładowaniu `/matches` | `context/archive/2026-11-03-async-match-recompute/plan.md:38`; `Services/MatchService.cs:297-305` | Kandydat dodany przez cudzy recompute może nie pojawić się na otwartej liście drugiej osoby w ciągu ~10 s | docs — decyzja Q-02 (2026-11-30): obecne zachowanie jest zamierzone; PRD doprecyzowany (`prd.md`, NFR o ~10 s). Sygnał „lista się zmieniła” odłożony do `roadmap.md` → *Parked* |
| D-03 | Plan zostawia otwarte: "S-05 must decide whether that counts twice in scoring" `want-to-watch-list/plan-brief.md:51` | Film ulubiony u obu i jednocześnie na obu watchlistach wchodzi do `H` i do `W`, więc w `r = 2H + W` waży 3 zamiast 2 | `Services/MatchService.cs:222-236`; `Services/MatchScoringService.cs:48-52` | Wynik Core zależy od nierozstrzygniętej reguły | docs — decyzja Q-06 (2026-11-30): film liczy się do obu sygnałów, obecne zachowanie jest regułą; dopisane do `prd.md` §Business Logic |
| D-04 | Znajomość jest jednostronna; `/friends` rozdziela „Znajomi” i „Dodali Cię do znajomych” (`first-message-to-friend/plan-brief.md:21`) | Kontrakt `FriendResponse` opisuje też osoby, które nie są znajomymi; rozmówca w `ConversationResponse.With` to zawsze `FriendResponse` | `Contracts/FriendResponse.cs:3-4`; `Contracts/ConversationResponse.cs:3-4` | Nazwa w kodzie przeczy pojęciu z dokumentów (B-02); nowy kod może uznać „dodali mnie” za znajomych | code |
| D-05 | Kandydat to "candidate users" `prd.md:82` | Kontrakt nazywa kandydata `UserId`, UI nazywa go `match` | `Contracts/MatchResponse.cs:9-10`; `ClientApp/src/app/matches/matches.component.html:40` | `UserId` znaczy w API cztery różne role (B-06) | code |
| D-06 | Wynik to "compatibility score" (`prd.md:80`); „Dopasowania” to lista (`ClientApp/src/app/app.routes.ts:27`) | UI używa „Dopasowanie” także jako etykiety wyniku | `ClientApp/src/app/matches/matches.component.html:2,70` | Jedno słowo na listę i na liczbę w UI (B-03) | code |
| D-07 | PRD nie definiuje „highly-rated”, „strong match”, skali ocen ani wag (`prd.md:64`, `roadmap.md:118`) | Kod i plan definiują je dokładnie: favorite ≥ 7, strong `H + W ≥ 1`, skala 1–10, `50·t + 50·p`, 20/5 | `Services/MatchScoringService.cs:14-15,55-59`; późniejsza decyzja `context/archive/2026-11-03-ranked-match-list/plan.md:48-62` | Reguły Core żyją tylko w archiwalnym planie i w kodzie | docs |
| D-08 | Decyzja Q-03 (2026-11-30): `POST /api/matches/recompute` tylko poza produkcją | Endpoint działa w każdym środowisku dla każdego zalogowanego | `Endpoints/MatchesEndpoints.cs:27,66` | Każdy użytkownik może wymusić synchroniczne, kosztowne przeliczenie z pominięciem debounce. `scripts/seed-test-users.mjs --recompute` (domyślnie produkcja, `:20,191`) przestanie działać na produkcji, ale od S-06 przeliczenie i tak jest automatyczne | code |
| D-09 | "A successful write can no longer lose its recompute" `context/changes/refactor-opportunities/plan-brief.md:98` | Zapis Identity (`UserStore.UpdateAsync`, np. `/api/auth/manage/info` albo liczenie nieudanych logowań) nadpisuje wszystkie kolumny użytkownika. Stempel `MatchesRequestedAt` nie rotuje `ConcurrencyStamp`, więc taki zapis może cofnąć świeży stempel | `Services/ProfileService.cs:56-61` (opis zachowania Identity); `Services/MatchRecomputeTrigger.cs:36-39` ("no ConcurrencyStamp rotation needed for a bookkeeping stamp") | Wąskie okno: przeliczenie jest już w kolejce w pamięci, więc ginie tylko wtedy, gdy proces zrestartuje się, zanim worker je wykona. Sweep nie uzna wtedy użytkownika za pending | code |

## Stale documents

- `prd.md:97`: "recompute is triggered only by a user's own movie-list writes". Zastąpione przez "Triggers \| 6 movie writes + city + display name" (`async-match-recompute/plan-brief.md:21`) oraz "a user's list can grow from others' recomputes" (`ranked-match-list/plan-brief.md:59`).
- `prd.md:31,45` („request a match”). Zastąpione przez "Button \| Removed from UI; `POST /recompute` kept for scripts/tests" (`async-match-recompute/plan-brief.md:27`).
- `prd.md:62` ("cities/counties/voivodeships"). Zastąpione przez "Localities only (no counties/voivodeships)" (`set-home-city/plan-brief.md:23`).
- `prd.md:38` i `prd.md:52` (dwa różne warunki wiadomości). Zastąpione przez "A friendship in either direction opens the pair; both read and send" (`first-message-to-friend/plan-brief.md:29`).
- `prd.md:64,82` (lista "never disappears"). Uzupełnione o "rows only vanish on account deletion" (`ranked-match-list/plan-brief.md:31`).
- `want-to-watch-list/plan-brief.md:23` ("409 already rated" przy „Obejrzałem”). Zastąpione przez "it overwrites the rating with the new one (latest opinion wins …)" (`want-to-watch-list/plan.md:255`).
- `prd.md:56` ("email + password / OAuth"). OAuth odłożony (`roadmap.md:225`).
- Do tej listy dochodzi D-07: definicje z planu S-05 nie trafiły do PRD.

## Ranking

| # | candidate | kind | subdomain | status | related IDs | reason | done when |
|---|---|---|---|---|---|---|---|
| 1 | Para dopasowania (match pair) | aggregate | Core | enforced (app only); Q-01 rozstrzygnięte: para | R-01, R-03, R-11, R-12, B-01, D-01, Q-01 | przesunięte w górę: blast radius = guardrail prywatności wiadomości | PRD opisuje match jako parę (zrobione 2026-11-30), a test pokazuje, że nie da się utrwalić tylko jednego kierunku pary, więc po każdej operacji obie strony mają te same prawa do rozmowy |
| 2 | On-demand recompute dostępny dla każdego | policy | Core | ignored (po decyzji Q-03) | R-22, B-04, D-08, Q-03 | ekspozycja: synchroniczne, kosztowne przeliczenie bez debounce na żądanie każdego zalogowanego | żądanie `POST /api/matches/recompute` na produkcji zwraca 404, a testy integracyjne (Development) nadal go używają |
| 3 | Stempel przeliczenia odporny na zapis Identity | policy | Core | declared | R-09, D-09, Q-05 | zapis Identity w oknie wyścigu może cofnąć `MatchesRequestedAt` | test: zapis Identity, który wczytał użytkownika przed stemplem i zapisuje go po nim, kończy się `ConcurrencyFailure` albo pozostawia stempel bez zmian |
| — | Brak limitów zapisów społecznościowych | policy | Supporting | enforced (świadomy brak, Q-04) | R-21 | zamknięte decyzją: brak limitu to świadome ograniczenie MVP | zrobione: `prd.md` §Non-Goals opisuje brak limitu |
| 4 | Świeżość listy drugiej strony | policy | Core | declared; Q-02 rozstrzygnięte: wariant 1 | R-10, D-02, Q-02 | NFR ~10 s nie ma strażnika; zakres zawężony do osoby, która zapisała | PRD wprost wyłącza drugą stronę pary z ~10 s (zrobione 2026-11-30), a test pokazuje, że po zapisie A lista A zawiera nowego kandydata w ciągu 10 s |
| 5 | Reguła gustu przy filmie na obu listach | policy | Core | enforced; Q-06 rozstrzygnięte: liczy się do obu | T-05, D-03, Q-06 | reguła była nierozstrzygnięta | PRD zapisuje regułę (zrobione 2026-11-30), a test `MatchScoringTests` z filmem ulubionym u obu i na obu watchlistach daje `r = 3` |
| 6 | Kwalifikacja / kompletny profil | aggregate (implicit) | Core | enforced | R-07, T-10 | ~8 kopii jednego predykatu, ryzyko rozjazdu | `rg "CityId != null && .*DisplayName != null" Services/` zwraca jedną definicję albo same jej użycia |
| 7 | Nazwy relacji społecznych | language | Supporting | enforced | B-02, B-06, D-04, D-05 | słownik API przeczy dokumentom | żaden kontrakt w `Contracts/` nie nazywa nie-znajomego `Friend…`, a pole kandydata w `MatchResponse` nie nazywa się `UserId` |
| 8 | Definicje Core w PRD | docs | Core | enforced | D-07 + *Stale documents* | reguły Core żyją w archiwum | `prd.md` zawiera progi favorite/strong, skalę 1–10, wzór wyniku i limity 20/5 oraz nie zawiera zdań z *Stale documents* |

**#1: przesunięte w górę ze względu na blast radius, bo od tego agregatu zależy guardrail prywatności wiadomości (`prd.md:38`).**
Para dopasowania nie ma typu. Istnieje jako dwa wiersze `Matches` zapisywane jednym zdaniem SQL (`Services/MatchService.cs:297-305`), a bramka rozmowy i dodawanie znajomego czytają tylko jeden kierunek (`Services/ConversationService.cs:36-41`).
Dokumenty same nie wiedzą, czy match to para, czy wpis listy (`refactor-opportunities/research.md:222`), więc pierwsza zmiana cyklu życia (usunięcie konta, „unmatch”) zdecyduje o tym przypadkiem, zamiast w modelu.

## Questions

| id | question | who can answer | unblocks |
|---|---|---|---|
| Q-01 | Czy match to symetryczna para (oba kierunki zawsze razem), czy wpis na liście jednego użytkownika, od którego zależy jego własny dostęp do rozmowy? **Odpowiedź (2026-11-30, product owner): symetryczna para; lista dopasowań to widok par jednej osoby.** Konsekwencja do rozważenia przy Q-02: zmiana pary dotyczy obu stron. | product owner | D-01, #1, B-01 |
| Q-02 | Czy druga strona lustra ma widzieć nowy wpis w ciągu ~10 s (pending), czy wystarczy przy następnym wejściu na `/matches`? **Odpowiedź (2026-11-30, product owner): wystarczy przy następnym otwarciu listy; ~10 s dotyczy osoby, która zapisała.** Oznaczanie drugiej strony jako pending odrzucone (kaskada przeliczeń). Osobny sygnał „lista się zmieniła” zapisany na później w `roadmap.md` → *Parked*. | product owner | D-02, R-10, #4 |
| Q-03 | Kto może wołać `POST /api/matches/recompute` na produkcji: każdy zalogowany, tylko skrypty/testy, czy nikt? **Odpowiedź (2026-11-30, product owner): tylko poza produkcją.** | product owner + operator | R-22, D-08, #2 |
| Q-04 | Czy MVP potrzebuje limitu wiadomości i dodawania znajomych, skoro moderacja jest odłożona? **Odpowiedź (2026-11-30, product owner): nie, to świadome ograniczenie MVP, zapisane w PRD §Non-Goals.** | product owner | R-21 |
| Q-05 | Czy wbudowane `MapIdentityApi` (`/api/auth/manage/info`) może zmienić `DisplayName`, `CityId` albo pominąć stamp pending? **Odpowiedź (2026-11-30, sprawdzone w kodzie): `DisplayName` i `CityId` nie, bo API ich nie przyjmuje, a wyścig zamyka rotacja `ConcurrencyStamp` (`Services/ProfileService.cs:56-61`). Stempel pending tak: zapis Identity w oknie wyścigu może go cofnąć (D-09).** | developer (właściciel modułu auth) | R-19, D-09, #3 |
| Q-06 | Czy film ulubiony u obu i jednocześnie na obu watchlistach ma liczyć się raz, czy jako `2H + W`? **Odpowiedź (2026-11-30, product owner): liczy się do obu sygnałów, obecne zachowanie jest regułą.** | product owner | D-03, #5 |

## Unknowns and limitations

- **Dokumenty:**
  - Pewne są tylko PRD i shape-notes (requirements).
  - Narracja: przeczytano 11 z 15 dokumentów; recenzje i plany testów/CI tylko po tytułach (`1-docs-language.md:8`). Mogą zawierać doprecyzowania reguł.
  - Brak README i brak osobnego słownika.
- **Kod:**
  - Testy i e2e nie były czytane jako źródło reguł, więc nie potwierdzam, które strażniki mają testy.
  - Kodu Identity (`MapIdentityApi`) nie badano (Q-05).
  - Logikę komponentów UI przeczytano tylko wyrywkowo.
- **Usunięcie konta:** kaskady w DB są gotowe, ale endpointu nie ma. Otwarte pozostaje pytanie, czy przyszła funkcja ma oznaczać pending użytkowników, którzy mieli usuniętą osobę na liście (`context/changes/match-flow-analysis/research.md:338`). Dotyczy też Q-01.
- **Drobne rozjazdy w samym kodzie, poza modelem:**
  - UI mapuje 409 dla `GET /api/matches`, którego endpoint nie zwraca (`ClientApp/src/app/matches/matches.service.ts:47` vs `Endpoints/MatchesEndpoints.cs:30-36`).
  - Komentarz `ClientApp/src/app/friends/friends.service.ts:43` pomija warunek dopasowania z bramki.
- **Konfiguracja produkcyjna:** dla R-10 i R-22 znaczenie mają ustawienia Fly (liczba maszyn) i realny ruch. Repo ich nie rozstrzyga.
