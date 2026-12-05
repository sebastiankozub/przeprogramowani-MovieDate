# Evidence: rules guarded in the code

Zakres: całe repozytorium wg `context/domain/evidence/0-sources.md` (bez ścieżek wykluczonych). Przeszukane warstwy:
- baza danych: `Data/AppDbContext.cs` (`OnModelCreating`), ciała migracji `Data/Migrations/2026*_*.cs` (bez `*.Designer.cs` i snapshotu);
- logika: `Services/*.cs` (wszystkie 14 plików przeczytane w całości);
- wejścia: `Endpoints/*.cs`, `Program.cs`, `Contracts/*.cs` (grep atrybutów walidacji), `appsettings.json` (sekcja `MatchRecompute`);
- UI: `ClientApp/src/app/**` (routing, guard, interceptor, `[disabled]`, walidatory formularzy, `canXxx()`);
- seed/release: `Data/MigrationRunner.cs`, `Data/MovieCatalogSeeder.cs`, `Data/CityCatalogSeeder.cs` (grep).

Wzorce: `CheckConstraint`, `HasKey`, `IsUnique`, `OnDelete`, `nullable`, `Outcome` enumy (`*Outcome`), `return *.NotFound/Duplicate/Invalid*`, `catch ... SqlState`, `BeginTransactionAsync`, `CurrentTransaction`, `AddHostedService`, `RequireAuthorization`, `[disabled]`, `Validators.`.
Nie pokryto: testów (`tests/`, `*.spec.ts`, `ClientApp/e2e`) — nie czytane jako źródło reguł; endpointów wbudowanych `MapIdentityApi<AppUser>` (`Endpoints/AuthEndpoints.cs:70`) poza konfiguracją Identity; plików JSON seedów (tylko walidacja ładowania).

Etykiety: **evidence** = odczytane w kodzie w tej sesji; **inference** = mój wniosek; **unknown** = nie ustalone.

## Guarded rules

Kolumna „reguła” to mój opis (inference); cytaty z kodu w cudzysłowie.

### Ocena (`WatchedMovie.Rating`)

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| Ocena filmu to liczba całkowita 1–10 | DB: `CK_WatchedMovies_Rating` `"\"Rating\" BETWEEN 1 AND 10"` — `Data/Migrations/20261102222211_AddMoviesAndRatings.cs:44`, model `Data/AppDbContext.cs:75-77`, stałe `MinRating = 1`/`MaxRating = 10` `Data/WatchedMovie.cs:6-7` | każdy zapis | hard (data) | błąd generyczny (wyjątek DB) — nie osiągalny przez API, bo app sprawdza wcześniej |
| (ta sama) | app: `IsValidRating` `Services/WatchedMoviesService.cs:40-41`, użyte w `AddAsync` `:58-61`, `UpdateRatingAsync` `:109-112`, `MarkWatchedAsync` `Services/WatchlistService.cs:112-115` | POST `/api/watched`, PUT `/api/watched/{movieId}`, POST `/api/watchlist/{movieId}/watched` — wszystkie znalezione zapisy | hard (app) | named error: `WatchedMovieOutcome.InvalidRating` → 400 `"Rating must be between 1 and 10."` (`Endpoints/WatchedMoviesEndpoints.cs:99-102`, `Endpoints/WatchlistEndpoints.cs:92-95`) |
| (ta sama) | UI: lista wyboru `ratings` 1..10 `ClientApp/src/app/movies/movies.component.ts:22`, `ClientApp/src/app/watchlist/watchlist.component.ts:21`; przycisk wyłączony bez oceny `movies.component.ts:52-53`, `watchlist.component.html:48` | ekrany `/movies`, `/watchlist` | client-only (dubluje backend) | przycisk `[disabled]` |

### Lista obejrzanych i watchlista (unikalność, własność)

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| Film najwyżej raz na liście obejrzanych użytkownika | DB: PK `(UserId, MovieId)` `Data/AppDbContext.cs:61` | każdy zapis | hard (data) | — |
| (ta sama) | app: pre-check `Services/WatchedMoviesService.cs:69-72`; wyścig: `UniqueViolation` → Duplicate `:91-95` | POST `/api/watched` | hard (app) | named error: `WatchedMovieOutcome.Duplicate` → 409 `"This movie is already on your watched list."` (`Endpoints/WatchedMoviesEndpoints.cs:104-106`) |
| Film najwyżej raz na watchliście użytkownika | DB: PK `(UserId, MovieId)` `Data/AppDbContext.cs:82`; app: `Services/WatchlistService.cs:56-59`, `:70-74` | POST `/api/watchlist` | hard (data) + hard (app) | named error: `WatchlistOutcome.Duplicate` → 409 `"This movie is already on your watchlist."` (`Endpoints/WatchlistEndpoints.cs:55-57`) |
| Watchlista i lista obejrzanych są niezależne — film może być na obu | brak blokady; komentarz `"Independent of the watched list: a movie may be on both."` `Services/WatchlistService.cs:30-31`, `Data/WatchlistItem.cs:3` | POST `/api/watchlist`, POST `/api/watched` | — (świadomy brak guardu, evidence) | — |
| Wpisy tylko dla filmów z katalogu | DB: FK `MovieId` `Data/AppDbContext.cs:70-73`, `:91-94`; app: `Services/WatchedMoviesService.cs:63-67`, `Services/WatchlistService.cs:50-54` | POST `/api/watched`, POST `/api/watchlist` | hard (data) + hard (app) | named error: `NotFound` → 404 |
| Użytkownik widzi i zmienia tylko własne wpisy; cudze są nieodróżnialne od brakujących | app: każde zapytanie filtrowane `w.UserId == userId` (`Services/WatchedMoviesService.cs:47`, `:118`, `:136`; `Services/WatchlistService.cs:40`, `:90`); `userId` zawsze z claimu NameIdentifier `users.GetUserId(user)` (np. `Endpoints/WatchedMoviesEndpoints.cs:29`); komentarz `"another user's entries are indistinguishable from missing ones"` `Services/WatchedMoviesService.cs:33` | wszystkie read/write na `/api/watched`, `/api/watchlist` | hard (app) | named error: `NotFound` → 404 |
| Przeniesienie z watchlisty do obejrzanych wymaga, by film był na watchliście; ocena 1–10 | app: `Services/WatchlistService.cs:107-110` (NotFound), `:112-115` (InvalidRating); ponowna weryfikacja w transakcji `:158-166` | POST `/api/watchlist/{movieId}/watched` | hard (app) | named error: NotFound → 404 / InvalidRating → 400 / Duplicate → 409 `"This movie was rated concurrently; try again."` (`Endpoints/WatchlistEndpoints.cs:96-98`) |

### Katalog (`Movie`, `City`)

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| Film z katalogu nie może zniknąć, póki jest oceniony lub na watchliście | DB: `OnDelete(DeleteBehavior.Restrict)` `Data/AppDbContext.cs:69-73` (`"Catalog rows are never deleted while rated."`), `:90-94`; migracje `20261102222211_AddMoviesAndRatings.cs:56`, `20261102231500_AddWatchlist.cs:36` | każde usunięcie | hard (data) | błąd DB; w kodzie nie znaleziono żadnego usuwania katalogu (seedery: `"never deletes"` `Data/MovieCatalogSeeder.cs:8`, `Data/CityCatalogSeeder.cs:8`) |
| Miasto z katalogu nie może zniknąć, póki ktoś w nim mieszka | DB: `Restrict` `Data/AppDbContext.cs:43-47`, migracja `20261103042001_AddCities.cs:55` | każde usunięcie | hard (data) | jw. |
| Film/miasto identyfikowane unikalnie przez `WikidataId` | DB: unique index `Data/AppDbContext.cs:36`, `:56` | seed | hard (data) | — |
| Seed odrzuca wpis bez `WikidataId` lub `Title` | app: `Data/MovieCatalogSeeder.cs:66-72` | `--migrate` | hard (app) | named error → release kończy się kodem 1 (`Data/MigrationRunner.cs:38-41`) |

### Profil (`AppUser.DisplayName`, `AppUser.CityId`)

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| `DisplayName` ma 1–40 znaków po przycięciu, nie same spacje | app: `Services/ProfileService.cs:84-88`; `DisplayNameMaxLength = 40` `Data/AppUser.cs:8`; DB: tylko `character varying(40)` `Data/Migrations/20261103061452_AddMatches.cs:14-19` (pusty string dozwolony przez DB) | PUT `/api/profile/display-name` | hard (app) dla 1..40; DB tylko długość max | named error: `InvalidDisplayName` → 400 `"Display name must be 1–40 characters (not just spaces)."` (`Endpoints/ProfileEndpoints.cs:64-67`); wartość **silently corrects** — zapisywana przycięta (`ProfileService.cs:94`) |
| (ta sama) | UI: `canSaveName()` `ClientApp/src/app/profile/profile.component.ts:111-118` (także blokuje zapis identycznej nazwy) | `/profile` | client-only | `[disabled]` |
| Miasto domowe musi istnieć w katalogu | app: `Services/ProfileService.cs:51-54`; DB: FK `Data/AppDbContext.cs:44-47`; wyścig FK → 0 → NotFound `ProfileService.cs:72-76` | PUT `/api/profile/city` | hard (data) + hard (app) | named error: `ProfileOutcome.NotFound` → 404 |
| Raz ustawionych `DisplayName`/`CityId` nie da się wyczyścić | app: brak ścieżki zapisującej null — `SetCityAsync(int cityId)` `ProfileService.cs:49`, `SetDisplayNameAsync` odrzuca pusty `:85`; komentarz `"neither can be cleared"` `Services/MatchService.cs:54`; DB: oba nullable (`20261103042001_AddCities.cs:15-18`, `20261103061452_AddMatches.cs:14-19`) | endpointy `/api/profile/*`; **unknown** czy `MapIdentityApi` (`/api/auth/manage/info`) może je wyzerować — `UserStore.UpdateAsync` zapisuje wszystkie kolumny (komentarz `ProfileService.cs:57-61`), ale nie zmienia ich wartości | hard (app), DB dopuszcza null | — |
| Zmiana miasta nie cofa się po cichu przy wyścigu z Identity | app: rotacja `ConcurrencyStamp` `Services/ProfileService.cs:69-70`, `:94-95` | PUT `/api/profile/*` vs Identity | hard (app) | Identity dostaje ConcurrencyFailure (opis w `ProfileService.cs:56-61`) |

### Konto i dostęp

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| E-mail unikalny; hasło ≥ 8 znaków; potwierdzenie e-maila nie jest wymagane | app (Identity): `Endpoints/AuthEndpoints.cs:31`, `:24`, `:21-22` (`"Email verification is deferred"`); DB: `UserNameIndex` unique `20261102164639_AddIdentity.cs:205-209` (`EmailIndex` nie jest unikalny, `:200-203`) | `/api/auth/register` | hard (app) dla e-maila (DB unikalny tylko `NormalizedUserName`); inference: Identity API ustawia UserName = e-mail | błędy Identity (400) |
| (ta sama) | UI: `Validators.minLength(8)`, `Validators.email` `ClientApp/src/app/auth/register.component.ts:20-21` | `/register` | client-only (dubluje) | komunikat formularza |
| Wszystkie API domenowe wymagają zalogowania | `RequireAuthorization()` na grupach: `Endpoints/MoviesEndpoints.cs:16`, `CitiesEndpoints.cs:16`, `WatchedMoviesEndpoints.cs:24`, `WatchlistEndpoints.cs:28`, `ProfileEndpoints.cs:23`, `MatchesEndpoints.cs:27`, `FriendsEndpoints.cs:26`, `ConversationsEndpoints.cs:24`; UI `authGuard` na każdej trasie produktowej `ClientApp/src/app/app.routes.ts:10-45` | wszystkie `/api/*` poza `/api/auth` (Identity), `/health*`, `/weatherforecast` (`Program.cs:59-71`, brak autoryzacji — szablon, bez znaczenia biznesowego) | hard (app) | 401 (`AuthEndpoints.cs:45-49`) |
| Użytkownik identyfikowany po `AspNetUsers.Id`, nigdy po e-mailu | `users.GetUserId(user)` w każdym endpointcie domenowym; komentarze np. `Endpoints/MatchesEndpoints.cs:25-26` | wszystkie | hard (app) | 401 gdy brak |
| E-mail nigdy nie jest pokazywany innym; współrzędne/populacja miasta nie opuszczają serwera | read: `FriendsService.ToResponse` tylko `DisplayName` + miasto `Services/FriendsService.cs:38-39`; `MatchService.ListAsync` projekcja `Services/MatchService.cs:63-72`; `CityResponse(Id, Name, Voivodeship)` `Endpoints/CitiesEndpoints.cs:47`; komentarze `Data/AppUser.cs:10`, `Data/City.cs:5` | GET `/api/matches`, `/api/friends`, `/api/conversations/{id}`, `/api/cities` | hard (app) | — |
| Usunięcie konta usuwa jego oceny, watchlistę, dopasowania (obie strony), znajomości, wiadomości | DB: `Cascade` `Data/AppDbContext.cs:64-67`, `:85-88`, `:102-110`, `:123-131`, `:144-152` | usunięcie użytkownika | hard (data) | — ; w zakresie `Services/ Endpoints/ Data/` nie znaleziono endpointu usuwania konta (grep `DeleteAsync`) |

### Dopasowania (`Match`) i przeliczanie

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| Nie można być dopasowanym z samym sobą | DB: `CK_Matches_NotSelf` `Data/AppDbContext.cs:115`, `20261103061452_AddMatches.cs:36`; app: `u.Id != userId` `Services/MatchService.cs:216` | recompute | hard (data) + hard (app) | — |
| Jedna para (user, candidate) = jeden wiersz | DB: PK `Data/AppDbContext.cs:99`; app: `ON CONFLICT ... DO UPDATE` `Services/MatchService.cs:322-326` | recompute | hard (data) | upsert (nie błąd) |
| Do przeliczenia/listy potrzebny kompletny profil (miasto + `DisplayName`) | app: `"1. The requester must have a city and a display name; nothing is written otherwise."` `Services/MatchService.cs:184-204`; kandydaci `:213-216`; predykat `MatchPending.IsPending` `Services/MatchPending.cs:15`; filtr listy `MatchService.cs:60` | recompute (worker + POST `/api/matches/recompute`), GET `/api/matches`, GET `/api/matches/status` | hard (app); DB dopuszcza null | named error: `MatchOutcome.ProfileIncomplete` → 409 `profile_incomplete` (`Endpoints/MatchesEndpoints.cs:79-82`); w workerze tylko log Debug (`Services/MatchRecomputeWorker.cs:43`) |
| (ta sama) | UI: komunikat `profileIncomplete` `ClientApp/src/app/matches/matches.component.ts:67-68` | `/matches` | client (informacyjnie) | — |
| Lista jest append-only: wiersze tylko wstawiane lub przeliczane, nigdy usuwane (poza kaskadą) | app: `"Rows are only ever inserted or re-scored here — never deleted"` `Services/MatchService.cs:31-33`; brak `Matches.Remove`/`ExecuteDelete` w `Services Endpoints Data` (grep); kandydat nieuprawniony zachowuje stary wynik `"(ineligible ones keep their last score)"` `:253-254`; `FirstMatchedAt` zachowany przy konflikcie `:292-293`, `:322-326` | recompute | hard (app) | — |
| Dopasowanie jest lustrzane: A→B zapisane razem z B→A z tym samym wynikiem | app: `UpsertMirroredAsync` jedno zdanie SQL dla obu kierunków `Services/MatchService.cs:300-328`; symetria wzoru `"score(A, B) == score(B, A)"` `Services/MatchScoringService.cs:4-5` | recompute | hard (app); brak ograniczenia DB wymuszającego istnienie lustra | — |
| Wynik = `50·t + 50·p`; ulubiony film to ocena ≥ 7; „strong” = ≥ 1 wspólny ulubiony lub z watchlisty | app: `Services/MatchScoringService.cs:15`, `:55-56`, `:59` | recompute | hard (app) | — |
| Na jedno przeliczenie maks. 20 nowych „strong” kandydatów; lista dopełniana najbliższymi do 5 | app: `MaxNewStrongCandidates = 20` `Services/MatchService.cs:39`, `:256-262`; `MinListSize = 5` `:42`, `:264-273` | recompute | hard (app) | — |
| Wspólne tytuły: maks. 5 każdego rodzaju w odpowiedzi | app: `MaxSharedTitles = 5` `Services/MatchService.cs:45`, `:368-377` | GET `/api/matches` | hard (app) | silently truncates (obcina, liczniki pełne w `SharedFavorites`/`SharedWatchlist`) |
| Każdy zapis zmieniający dopasowania oznacza użytkownika jako „pending” w tej samej transakcji | app: `StampAsync` wymaga otwartej transakcji `Services/MatchRecomputeTrigger.cs:27-31`; wołane przez `ProfileService.cs:118`, `WatchedMoviesService.cs:156`, `:178`, `WatchlistService.cs:223` (i pośrednio `MoveToWatchedAsync` przez `WatchedMoviesService`) | PUT `/api/profile/*`, POST/PUT/DELETE `/api/watched`, POST/DELETE `/api/watchlist`, POST `/api/watchlist/{id}/watched` | hard (app) | generic error: `InvalidOperationException` gdy brak transakcji (kontrakt deweloperski) |
| `MatchesComputedAt` tylko rośnie | app: warunkowy update `Services/MatchService.cs:283-285` (`"forward-only"`) | recompute | hard (app) | silently skips (starszy recompute nie cofa znacznika) |
| Znaczniki czasu pending z jednego zegara (DB) pod blokadą wiersza | app: `LockUserAndReadDbTimeAsync` `FOR NO KEY UPDATE` + `clock_timestamp()` `Services/UserRowLockExtensions.cs:24-29`; użycie `MatchService.cs:182`, `MatchRecomputeTrigger.cs:34` | stamp + recompute | hard (app) | — |

### Znajomi (`Friendship`)

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| Znajomego można dodać tylko z własnej listy dopasowań | app: `MatchedCandidates` `Services/FriendsService.cs:98-102`, użyte `:48-55`; komentarz `"A user can only add someone from their own match list."` `:29` | POST `/api/friends` | hard (app); DB nie wiąże `Friendships` z `Matches` | named error: `FriendOutcome.NotFound` → 404 (pokrywa też nieznane id i samego siebie, `:13`) |
| (ta sama) | UI: przycisk „Dodaj do znajomych” tylko przy wierszu dopasowania `ClientApp/src/app/matches/matches.component.html:73-83` | `/matches` | client-only (dubluje) | — |
| Nie można dodać siebie | DB: `CK_Friendships_NotSelf` `Data/AppDbContext.cs:136`, `20261103145617_AddFriendsAndMessages.cs:26`; app: pośrednio (brak wiersza `Match` z samym sobą) | POST `/api/friends` | hard (data) | 404 |
| Znajomość jednostronna, raz na parę (user → friend) | DB: PK `(UserId, FriendId)` `Data/AppDbContext.cs:120`; app: `Services/FriendsService.cs:57-60`, wyścig `UniqueViolation` `:68-73`; komentarz `"One-sided friendship"` `Data/Friendship.cs:4` | POST `/api/friends` | hard (data) + hard (app) | named error: `FriendOutcome.Duplicate` → 409 `already_friend` (`Endpoints/FriendsEndpoints.cs:53-56`); UI przy 409 oznacza wiersz jako znajomy `ClientApp/src/app/matches/matches.component.ts:110-113` |
| Lista „dodali mnie” pokazuje tylko tych, których nie dodałem z powrotem | read: `Services/FriendsService.cs:87-90` | GET `/api/friends` | hard (app) | — |

### Rozmowy (`Message`)

| reguła (inference) | guarded at | paths covered | strictness | failure handling |
|---|---|---|---|---|
| Para może rozmawiać tylko gdy jest dopasowana (wiersz caller → other) **i** istnieje znajomość w dowolnym kierunku; dla innych rozmowa „nie istnieje” | app: `CanTalkAsync` `"The gate: a match row (caller → other) exists AND a friendship exists in either direction."` `Services/ConversationService.cs:36-41`; użyte `GetAsync` `:46-49`, `SendAsync` `:90-93` | GET `/api/conversations/{userId}`, POST `/api/conversations/{userId}/messages` — oba znalezione | hard (app); DB brak (tylko FK + CK) | named error: `ConversationOutcome.NotFound` → 404 sprawdzane przed walidacją treści (`Endpoints/ConversationsEndpoints.cs:22-23`) |
| (ta sama) | UI: link „Napisz” przy dopasowaniu tylko gdy `match.isFriend` (`matches.component.html:73-74`), oraz na liście znajomych i „dodali Cię” (`friends.component.html:29`, `:44`); komunikat `CONVERSATION_NOT_ALLOWED` `ClientApp/src/app/friends/friends.service.ts:44` | `/matches`, `/friends`, `/friends/:userId` | client-only (dubluje) | — |
| Nie można pisać do siebie | DB: `CK_Messages_NotSelf` `Data/AppDbContext.cs:157`, `20261103145617_AddFriendsAndMessages.cs:55`; app: `userId != otherId` `Services/ConversationService.cs:38` | POST messages | hard (data) + hard (app) | 404 |
| Treść wiadomości 1–2000 znaków po przycięciu | app: `Services/ConversationService.cs:95-99`; `BodyMaxLength = 2000` `Data/Message.cs:9`; DB `character varying(2000)` NOT NULL `20261103145617_AddFriendsAndMessages.cs:49` (pusty string dozwolony przez DB); UI `canSend()` `ClientApp/src/app/friends/conversation.component.ts:72-75` | POST messages | hard (app); DB tylko max | named error: `InvalidBody` → 400 (`Endpoints/ConversationsEndpoints.cs:55-58`); **silently corrects** — zapis przyciętej treści `ConversationService.cs:101` |
| Rozmowa zwraca maks. 100 ostatnich wiadomości | app: `MaxMessages = 100` `Services/ConversationService.cs:34`, `:63-70` | GET conversation | hard (app) | silently truncates (brak stronicowania) |

## Soft and client-only rules

- **Brak reguł „soft” w sensie „jedna ścieżka zapisu omija sprawdzenie”** w przeszukanym zakresie (inference): każdy znaleziony zapis do `WatchedMovies`, `WatchlistItems`, `Friendships`, `Messages`, `Matches`, `AspNetUsers.CityId/DisplayName` przechodzi przez jedną metodę serwisu z guardem.
- **Ryzyko bypassu do zbadania (unknown):** wbudowane endpointy `MapIdentityApi<AppUser>()` (`Endpoints/AuthEndpoints.cs:70`, m.in. `/api/auth/manage/info`) zapisują `AppUser` przez `UserStore.UpdateAsync`. Nie ustalono, czy jakakolwiek z nich może zmienić `DisplayName`/`CityId` albo `MatchesRequestedAt` — nie stampują recompute (`Services/MatchRecomputeTrigger.cs:7-8` wymienia tylko trzy serwisy).
- **Client-only, bez odpowiednika na serwerze:** `canSaveName()` blokuje zapis nazwy identycznej z obecną (`ClientApp/src/app/profile/profile.component.ts:117`) — serwer przyjmie i zestampuje recompute (`Services/ProfileService.cs:91-95`). Bez znaczenia dla danych (inference).
- Pozostałe guardy UI (ocena 1–10, długość wiadomości/nazwy, hasło ≥ 8, przycisk znajomego tylko na dopasowaniu) **dublują** guardy serwera — nie są jedyną ochroną.
- **Reguły egzekwowane tylko w aplikacji, przy których DB przyjąłby naruszenie** (hard (app), nie hard (data)): znajomy tylko z listy dopasowań; bramka rozmowy; lustrzanie `Match`; kompletność profilu; niewymazywalność `DisplayName`/`CityId`; minimalna długość `DisplayName` i `Body` (DB przyjmie `''`); append-only `Matches`.

## Writers that work against a guard

- **`MarkWatchedAsync` nadpisuje istniejącą ocenę** zamiast zwracać Duplicate jak `AddAsync`: `"Re-watch: an already-rated movie gets the new rating (latest opinion wins, as on /movies)"` `Services/WatchlistService.cs:140-145`; jeśli ocena znikła w międzyczasie — tworzy nową `:146-150`. Celowe (komentarz), ale omija regułę Duplicate z `Services/WatchedMoviesService.cs:69-72`.
- **`POST /api/matches/recompute`** (`Endpoints/MatchesEndpoints.cs:66-87`) uruchamia przeliczenie synchronicznie, z pominięciem debounce kolejki (`Services/MatchRecomputeQueue.cs`). SPA go nie wywołuje (grep `recompute` w `ClientApp/src/app` — tylko komentarze); ścieżka tylko-API.
- **`GET /api/matches/status` ma efekt uboczny** — wstawia do kolejki (`Endpoints/MatchesEndpoints.cs:57-60`, `"self-heal"`). GET nie jest czystym odczytem.
- **Kandydaci, którzy przestali spełniać warunki, zostają na liście z ostatnim wynikiem** (`Services/MatchService.cs:253`) — ale `ListAsync` ich nie pokazuje, jeśli nie mają miasta/nazwy (`:60`). Ponieważ obu nie da się wyczyścić (patrz wyżej), filtr jest w praktyce martwy (komentarz `:54-55`).
- Nie znaleziono back doorów (resetów, adminów, nadpisań) w `Services/`, `Endpoints/`, `Data/` (grep `Remove|ExecuteDelete|DeleteAsync`: tylko `WatchedMoviesService.cs:137`, `WatchlistService.cs:91`, `:160` — wszystkie własne wpisy użytkownika).

## Failure handling

| miejsce | typ | uwaga |
|---|---|---|
| `Services/MatchRecomputeWorker.cs:49-52` | **logs and continues** | błąd przeliczenia logowany `LogError`, worker idzie dalej; użytkownik zostaje „pending” w DB (komentarz `:7-8`) |
| `Services/MatchRecomputeWorker.cs:43` | **logs and continues** | wynik `ProfileIncomplete`/`NotFound` tylko na poziomie `LogDebug` |
| `Services/MatchRecoverySweep.cs:45-50` | **logs and continues** | `LogWarning`, host działa dalej |
| `Services/MatchService.cs:154-159` | **swallowed silently** (retry) | naruszenie FK połykane bez logu i ponawiane do `MaxAttempts = 3` (`:49`); po trzecim wyjątek leci dalej |
| `Services/ProfileService.cs:72-76` | silently maps | FK (miasto usunięte w międzyczasie) → 0 → `NotFound`, bez logu |
| `Services/FriendsService.cs:68-79`, `Services/ConversationService.cs:108-113`, `Services/WatchedMoviesService.cs:91-101`, `Services/WatchlistService.cs:70-79` | named error | wyjątki DB (unique/FK) mapowane na `Duplicate`/`NotFound`, bez logu |
| `Services/ProfileService.cs:84`, `:94`; `Services/ConversationService.cs:95`, `:101` | **silently corrects** | przycinanie `DisplayName` i `Body` przed zapisem |
| `Services/MatchService.cs:283-285` | **silently skips** | starszy recompute nie przesuwa `MatchesComputedAt` wstecz — celowe |
| `Endpoints/*` (np. `MatchesEndpoints.cs:84`) | generic error | nieznany `Outcome` → `ArgumentOutOfRangeException` (500) |
| `Data/MigrationRunner.cs:38-41` | named exit code | błąd migracji/seedu → log + kod 1 |

## Atomicity

| operacja | transakcja? | cytat |
|---|---|---|
| Dodanie/zmiana/usunięcie oceny + stamp pending | tak, jedna transakcja w execution strategy | `Services/WatchedMoviesService.cs:164-188`; enqueue po commit `:190-193` (in-memory, poza transakcją) |
| Dodanie/usunięcie z watchlisty + stamp | tak | `Services/WatchlistService.cs:210-233`; enqueue `:235-238` |
| Przeniesienie watchlista → obejrzane (ocena + usunięcie wpisu + stamp) | tak, jedna transakcja; zagnieżdżone zapisy dołączają (`CurrentTransaction is not null` `WatchedMoviesService.cs:151-160`); `verifySucceeded` przy utraconym potwierdzeniu commitu | `Services/WatchlistService.cs:120-125`, `:137-169`, `:183-200` |
| Zmiana miasta / nazwy + stamp | tak | `Services/ProfileService.cs:108-121`; enqueue `:128` |
| Przeliczenie: blokada, odczyty, upsert lustrzany (obie strony jednym zdaniem), `MatchesComputedAt` | tak, jedna transakcja | `Services/MatchService.cs:173-288`, upsert `:315-328` |
| Dodanie znajomego | pojedynczy `SaveChanges`; sprawdzenie listy dopasowań (`FriendsService.cs:48`) **poza** transakcją — check-then-insert, wyścigi łapane przez PK/FK `:68-79` | inference: bezpieczne, bo `Matches` nie są usuwane poza kaskadą (FK) |
| Wysłanie wiadomości | jw.: bramka `ConversationService.cs:90` poza transakcją, insert `:102-106` | inference: jw. |
| Release: migracje → seed filmów → seed miast | **osobne** zapisy (`Data/MigrationRunner.cs:26`, `:30`, `:33`; każdy seeder własny `SaveChangesAsync` `MovieCatalogSeeder.cs:54`, `CityCatalogSeeder.cs:62`) | **finding:** błąd seedu miast zostawia zatwierdzone migracje i seed filmów; łagodzone idempotentnym upsertem i kodem 1 |
| Commit zapisu → enqueue | nie atomowe (DB vs pamięć) | **finding (świadome):** utrata kolejki przy restarcie leczona przez `MatchRecoverySweep` i `GET /status` (`Services/MatchRecomputeQueue.cs:23-24`) |

## Scheduled and asynchronous work

| praca | trigger | handler | czy trigger dociera |
|---|---|---|---|
| Debounced przeliczenie dopasowań | `MatchRecomputeTrigger.Enqueue` po commit (`ProfileService.cs:128`, `WatchedMoviesService.cs:192`, `WatchlistService.cs:129`, `:237`) → `MatchRecomputeQueue.Enqueue` (`MatchRecomputeQueue.cs:33-42`) | `MatchRecomputeWorker` `PeriodicTimer(PollInterval)` → `TakeDue` → `MatchService.RecomputeAsync` (`MatchRecomputeWorker.cs:19-27`, `:41-42`) | tak: `AddHostedService<MatchRecomputeWorker>` `Endpoints/MatchRecomputeEndpoints.cs:24`, wywołane z `Program.cs:18`; kolejka singleton `:20`; config `appsettings.json:10-14` (`QuietPeriod` 2 s, `MaxDelay` 5 s, `PollInterval` 250 ms), walidacja na starcie `MatchRecomputeEndpoints.cs:16-19` |
| Odzysk po restarcie | start procesu | `MatchRecoverySweep` — jednorazowo, enqueue wszystkich `MatchPending.IsPending` (`MatchRecoverySweep.cs:28-37`) | tak: `AddHostedService<MatchRecoverySweep>` `MatchRecomputeEndpoints.cs:27` |
| Samoleczenie | `GET /api/matches/status` gdy pending i nie w kolejce (`MatchesEndpoints.cs:57-60`) | ta sama kolejka/worker | tak; SPA polluje co 2 s do 30 s (`ClientApp/src/app/matches/matches.component.ts:14-16`, `:138-145`) |
| Worker i sweep nie startują w `--migrate` | `Program.cs:25-28` zwraca przed `app.Run()` | — | evidence |

Inference: kolejka jest per-maszyna i w pamięci (`MatchRecomputeQueue.cs:20-24`); zapis obsłużony na maszynie A nie trafia do kolejki maszyny B — leczone przez `/status` lub sweep. Brak handlera bez triggera i triggera bez handlera.

Nie znaleziono w zakresie `Services/`, `Endpoints/`, `Program.cs` żadnych innych zadań okresowych (wygasanie, przypomnienia, czyszczenie) — grep `AddHostedService` zwraca tylko dwa powyższe.

## Unknowns

- Czy endpointy `MapIdentityApi` (`/api/auth/manage/info` i pokrewne) mogą zmienić pola domenowe `AppUser` lub e-mail tak, by naruszyć reguły profilu/pending — nie badano kodu Identity.
- Czy istnieje jakakolwiek ścieżka usunięcia konta (kaskady w DB są gotowe, endpointu nie znaleziono w `Endpoints/`; `MapIdentityApi` nie zawiera delete — inference z wiedzy o frameworku, niezweryfikowane w tej sesji).
- Brak limitów szybkości (grep `AddRateLimiter|RequireRateLimiting|Idempot` — 0 trafień w `*.cs` poza `bin/obj`): brak limitu wiadomości / dodawania znajomych. Nie wiadomo, czy to zamierzone.
- Unikalność e-maila: DB ma unikalny tylko `NormalizedUserName` (`20261102164639_AddIdentity.cs:205-209`); unikalność e-maila jest w Identity (`AuthEndpoints.cs:31`). Równoległe rejestracje z tym samym e-mailem — chroni je tylko unikalność UserName, przy założeniu UserName = e-mail (niezweryfikowane).
- Testy nie były czytane — nie potwierdzam, które guardy są pokryte testami.

## Commands run

- `ls Endpoints Services Data Contracts Data/Migrations`, `find ClientApp/src/app -name "*.ts"`, `wc -l`
- `cat -n` wszystkich plików w `Data/*.cs` (encje, `AppDbContext`, `DataServiceExtensions`, `MigrationRunner`, `MovieCatalogSeeder`), `Endpoints/*.cs`, `Services/*.cs`, `Program.cs`
- `grep -nE "CheckConstraint|unique: true|migrationBuilder.Sql|onDelete|nullable: true"` na migracjach; `sed -n` fragmentów `AddMatches`, `AddIdentity`
- `grep -rnE "DeleteAsync|Matches\.Remove|...|ExecuteDelete"`, `grep "\[(Range|Required|...)"` w `Contracts`, `grep MatchRecompute appsettings*.json`, `grep AddRateLimiter|Idempot`
- `cat -n` / `grep` w `ClientApp/src/app`: `app.routes.ts`, `auth.guard.ts`, `auth.interceptor.ts`, `shared/api-errors.ts`, `[disabled]|Validators.|canXxx`, fragmenty `matches`, `friends`, `profile`, `movies`, `watchlist`
