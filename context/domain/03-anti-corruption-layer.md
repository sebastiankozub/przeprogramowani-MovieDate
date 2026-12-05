---
title: Anti-Corruption Layer — ASP.NET Core Identity
created: 2026-12-01
type: refactor-plan
head: b351ac4
status: plan (bez zmian w kodzie produkcyjnym)
related: context/domain/domain-distillation.md (D-09, R-09, R-19), context/map/repo-map.md (identity)
---

# Anti-Corruption Layer: ASP.NET Core Identity

To jest plan refaktoru. Kod produkcyjny nie był zmieniany. Wszystkie cytaty `plik:linia` sprawdziłem grepem przy `b351ac4`.

## Krok 0. Kontekst

- **Stack:** ASP.NET Core 10 (minimal API), EF Core 10 i Npgsql, ASP.NET Core Identity z cookies, Angular 22 SPA, xUnit z Testcontainers.
- **Warstwy w kodzie:** `Data/` (encje, DbContext), `Services/` (logika), `Endpoints/` (HTTP), `Contracts/` (DTO), `ClientApp/` (SPA), `tests/`. Regułę warstw opisuje `CLAUDE.md`.
- **Zależności zewnętrzne** (`movie-date.csproj`):
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore`
  - `Npgsql.EntityFrameworkCore.PostgreSQL`
  - `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`
  - `Microsoft.AspNetCore.OpenApi`
  - HealthChecks
- SPA zależy tylko od Angulara, Angular Material i rxjs.
- **Co dokumenty mówią o wymienialności:**
  - `context/foundation/tech-stack.md:24`: auth to "ASP.NET Core Identity or Keycloak", dodawany ręcznie.
  - `tech-stack.md:29`: "Keycloak rejected for MVP — it adds a separate service to deploy and operate". Odrzucenie dotyczy tylko MVP.
  - `context/foundation/roadmap.md:225`: OAuth odłożony (*Parked*).
  - `roadmap.md:228`: "Separate identity server", też odłożony.
  - Wniosek: dokumenty zakładają, że **dostawcę tożsamości da się później zmienić albo rozszerzyć**. Kod tego nie zapewnia (krok 3).

## Krok 1. Przeciekające zależności

### A. ASP.NET Core Identity (`Microsoft.AspNetCore.Identity`)

| warstwa | co zna z Identity | gdzie (plik:linia) |
|---|---|---|
| Data | encja domenowa *jest* encją Identity: `AppUser : IdentityUser` niesie `DisplayName`, `CityId` i stemple przeliczenia | `Data/AppUser.cs:1,6,11,14,19,25` |
| Data | `IdentityDbContext<AppUser>`; 10 FK do `AppUser` (watched, watchlist, matches ×2, friendships ×2, messages ×2) | `Data/AppDbContext.cs:2,8,39-41,64,85,102,107,123,128,144,149` |
| Services | wiedza o wewnętrznym zachowaniu `UserStore.UpdateAsync` (zapisuje wszystkie kolumny) i ręczna rotacja `ConcurrencyStamp` | `Services/ProfileService.cs:56-61,70,90,95` |
| Services | świadome *pominięcie* rotacji przy stemplu, które prowadzi do D-09 | `Services/MatchRecomputeTrigger.cs:36` |
| Services | tabela Identity `AspNetUsers` w surowym SQL blokady | `Services/UserRowLockExtensions.cs:25` |
| Services | profil domenowy czytany i zapisywany przez `db.Users` (tabela Identity), 13 miejsc w 6 plikach | `ConversationService.cs:51`; `FriendsService.cs:99,105`; `MatchRecomputeTrigger.cs:37`; `MatchRecoverySweep.cs:28`; `MatchService.cs:60,115,121,185,214,283`; `ProfileService.cs:37,66,91` |
| Endpoints | `UserManager<AppUser>` wstrzykiwany do każdego handlera tylko po to, żeby wywołać `GetUserId` (18 wywołań w 6 plikach) | `ConversationsEndpoints.cs:29,43`; `FriendsEndpoints.cs:31,41`; `MatchesEndpoints.cs:33,45,69`; `ProfileEndpoints.cs:28,40,50`; `WatchedMoviesEndpoints.cs:29,39,59,78`; `WatchlistEndpoints.cs:33,43,66,81` |
| Endpoints | rejestracja i endpointy Identity (to właściwe miejsce, czyli adapter) | `Endpoints/AuthEndpoints.cs:3,18-33,70,72` |
| Wire / SPA | kody błędów Identity (`PasswordTooShort`, `DuplicateUserName`, `InvalidEmail`…) i kształt `ValidationProblem.errors` zaszyte w SPA; parametr `?useCookies=true` | `ClientApp/src/app/auth/auth.service.ts:16-22,72,127-129` |
| Testy | 7 plików testów zna `UserManager`, `ConcurrencyStamp` albo `/api/auth`; np. asercje na `ConcurrencyStamp` | `tests/MovieDate.Tests/ProfileTests.cs:142,175` |

Identity jest więc obecne w **5 warstwach**: Data, Services, Endpoints, SPA i testy.

### B. Npgsql (wyjątki i dialekt Postgresa)

| co | gdzie |
|---|---|
| `using Npgsql` i rozpoznawanie `PostgresException`/`SqlState` w serwisach (9 miejsc w 5 plikach) | `ConversationService.cs:4,108`; `FriendsService.cs:5,68,74`; `MatchService.cs:4,381`; `ProfileService.cs:4,134`; `WatchedMoviesService.cs:4,91,96`; `WatchlistService.cs:5,70,75` |
| helper `IsForeignKeyViolation` zduplikowany | `MatchService.cs:381`, `ProfileService.cs:134` |
| `EF.Functions.ILike` w endpointach (z pominięciem warstwy serwisów) | `Endpoints/MoviesEndpoints.cs:39-42`, `Endpoints/CitiesEndpoints.cs:41-42` |
| dialekt w surowym SQL (`FOR NO KEY UPDATE`, `clock_timestamp()`, `unnest`, `ON CONFLICT`) | `UserRowLockExtensions.cs:25,28`; `MatchService.cs:319,322` |

Npgsql przecieka w **2 warstwach**: Services i Endpoints.

### C. Pozostałe

- **EF Core:** wpleciony świadomie w całą architekturę, bo `CLAUDE.md` umieszcza dostęp do danych w serwisach. To decyzja, nie przeciek.
- **Angular Material:** występuje tylko w UI, więc nie przekracza granicy.
- **DataProtection:** tylko w `AuthEndpoints`.

## Krok 2. Klasyfikacja i wybór #1

| zależność | (a) zasięg | (b) koszt wymiany dziś | (c) dokumenty deklarują wymienialność | skutek, który już wystąpił |
|---|---|---|---|---|
| **Identity** | 5 warstw, ~50 miejsc | wysoki: encja domenowa, tabela, FK, SQL, SPA i testy | **tak** (Keycloak, OAuth, osobny serwer tożsamości jako opcje na później) | **tak**: D-09, czyli zapis Identity może cofnąć stempel przeliczenia; R-19 wymagało ręcznej rotacji `ConcurrencyStamp` |
| Npgsql | 2 warstwy, ~15 miejsc | średni: Postgres to świadomy wybór, a SQL dialektu jest celowy (blokady, upsert) | nie | nie, tylko duplikacja |

**#1 to ASP.NET Core Identity.** Wygrywa na wszystkich trzech osiach. Najważniejsze jest jednak to, że jego zachowanie już psuje regułę domenową. `UserStore.UpdateAsync` zapisuje cały wiersz `AspNetUsers`, a w tym wierszu żyją pola domeny Matching. Domena musi więc znać wewnętrzną mechanikę biblioteki (`ConcurrencyStamp`) i jedno miejsce o niej zapomniało (D-09).

Npgsql zostaje jako #2, z małym ACL opisanym na końcu.

## Krok 3. Diagnoza

1. **Encja domenowa to typ biblioteki.**
   - `public class AppUser : IdentityUser` (`Data/AppUser.cs:6`) trzyma `DisplayName`, `CityId`, `MatchesRequestedAt` i `MatchesComputedAt` (`:11-25`).
   - Profil gustu, lokalizacja i stan przeliczenia, czyli pojęcia Core i Supporting, leżą w wierszu, którym zarządza Identity.
2. **Domena musi znać wnętrze biblioteki.**
   - Komentarz w `Services/ProfileService.cs:56-61` opisuje zachowanie `UserStore.UpdateAsync` ("writes every column") i tłumaczy, dlaczego trzeba rotować `ConcurrencyStamp`.
   - Ta sama wiedza jest powtórzona w `:90`.
   - W `Services/MatchRecomputeTrigger.cs:36` jest odwrotna decyzja: "no ConcurrencyStamp rotation needed for a bookkeeping stamp".
   - Dwa serwisy podjęły więc sprzeczne decyzje o tej samej mechanice biblioteki. Skutkiem jest D-09 (`domain-distillation.md`): zapis Identity w oknie wyścigu (np. `/api/auth/manage/info` albo liczenie nieudanych logowań) może cofnąć `MatchesRequestedAt`.
3. **18 identycznych odczytów tożsamości.**
   - Każdy handler bierze `UserManager<AppUser>` i woła `users.GetUserId(user)`, np. `Endpoints/MatchesEndpoints.cs:30-33`.
   - To ta sama rekonstrukcja „kim jest wołający” w 6 plikach, przez pełny `UserManager`, choć potrzebny jest tylko claim.
4. **Kontrakt wire Identity w SPA.**
   - `MapIdentityApi` (`Endpoints/AuthEndpoints.cs:70`) wystawia błędy Identity wprost.
   - SPA mapuje kody biblioteki na komunikaty (`ClientApp/src/app/auth/auth.service.ts:16-22`) i czyta kształt `errors` (`:127-129`).
   - Zmiana dostawcy (Keycloak, OAuth) zmienia więc kontrakt UI.
5. **Nazwa tabeli biblioteki w SQL domeny.** `"AspNetUsers"` w blokadzie wiersza (`Services/UserRowLockExtensions.cs:25`) i w 10 FK.
6. **Deklaracja kontra kod.**
   - Dokumenty zostawiają Keycloak i OAuth jako ścieżki na później (`tech-stack.md:24,29`, `roadmap.md:225,228`).
   - Przejście na zewnętrzny serwer tożsamości oznaczałoby dziś przeniesienie profilu i stempli z tabeli Identity, zmianę 18 handlerów, SQL blokady, SPA i testów.

## Krok 4. Projekt ACL

Zasada: Identity zostaje dostawcą kont i sesji (subdomena Generic), ale **nic poza adapterem nie zna jego typów ani tabeli**. Domena ma własny byt użytkownika i wąski port tożsamości.

### 4.1 Encja domenowa `UserProfile` (Data)

Jest to jedyne miejsce, które przechowuje pola domeny o użytkowniku. Ma osobną tabelę 1:1 z kontem.

```csharp
// Data/UserProfile.cs — brak using Microsoft.AspNetCore.Identity
public class UserProfile
{
    public const int DisplayNameMaxLength = 40;
    public string UserId { get; init; }          // PK = FK do konta (cascade)
    public string? DisplayName { get; private set; }
    public int? CityId { get; private set; }
    public DateTimeOffset? MatchesRequestedAt { get; private set; }
    public DateTimeOffset? MatchesComputedAt { get; private set; }

    public bool IsComplete => CityId != null && DisplayName != null;   // R-07, jedna definicja
}
```

- `AppUser : IdentityUser` traci pola domenowe i zostaje czystym kontem Identity. Zostaje w adapterze (patrz 4.3).
- **Efekt dla D-09 i R-19:** `UserStore.UpdateAsync` zapisuje tylko wiersz `AspNetUsers`. Nie ma już jak nadpisać profilu ani stempli. Rotacja `ConcurrencyStamp` w `ProfileService` przestaje być potrzebna, a D-09 znika strukturalnie, bez dodatkowego testu wyścigu.
- Blokada wiersza (`FOR NO KEY UPDATE`) przechodzi na `"UserProfiles"`. Nazwa tabeli Identity znika z SQL domeny.
- FK z `Matches`, `Friendships`, `Messages`, `WatchedMovies` i `WatchlistItems` wskazują na `UserProfiles.UserId`. Usunięcie konta kaskadowo usuwa profil, a za nim resztę, więc zachowanie się nie zmienia.

### 4.2 Port tożsamości (język domeny)

```csharp
// Services/ICurrentUser.cs
public interface ICurrentUser
{
    string? Id { get; }        // id konta wołającego; null = niezalogowany
}

// Services/IAccountEvents.cs — opcjonalnie, gdy dojdzie OAuth/Keycloak
public interface IAccountProvisioning
{
    Task EnsureProfileAsync(string userId, CancellationToken ct);  // profil powstaje przy pierwszym logowaniu/rejestracji
}
```

Handlery dostają `ICurrentUser` zamiast `UserManager<AppUser>` i `ClaimsPrincipal`. Przykład:

```csharp
// przed (×18): async (ClaimsPrincipal user, UserManager<AppUser> users, ...) => { var userId = users.GetUserId(user); ... }
// po:          async (ICurrentUser me, ...) => me.Id is null ? Results.Unauthorized() : ...
```

### 4.3 Adapter Identity (`Auth/`, jedyny katalog znający bibliotekę)

```
Auth/
  AppUser.cs                     // : IdentityUser, bez pól domenowych
  IdentityCurrentUser.cs         // ICurrentUser: IHttpContextAccessor → ClaimTypes.NameIdentifier
  IdentityAccountProvisioning.cs // po rejestracji: INSERT UserProfiles(UserId) ON CONFLICT DO NOTHING
  AuthEndpoints.cs               // przeniesione z Endpoints/: AddIdentityApiEndpoints, MapIdentityApi, logout, me
  AuthErrorTranslator.cs         // (faza 5) kody Identity → kody domeny dla SPA
```

- `AppDbContext` dalej dziedziczy po `IdentityDbContext<AppUser>`, bo tak Identity utrwala konta. To jedyne miejsce w `Data/`, które importuje Identity, i jest to świadomy szew persystencji. Druga opcja, osobny `AuthDbContext`, jest droższa i nic nie daje przy jednej bazie.
- Kontrakt `MeResponse` (`Endpoints/AuthEndpoints.cs:85`) jest już domenowy (tylko email).

### 4.4 Rozstrzygnięcia zależne od kontraktu biblioteki

- **Czy `UserStore.UpdateAsync` naprawdę zapisuje wszystkie kolumny?**
  - Tak. EF Core śledzi całą encję `AppUser`, a `UserStore.UpdateAsync` wywołuje `Context.Update(user)`, co oznacza wszystkie właściwości jako zmodyfikowane. Dlatego poprawka optymistyczna (`ConcurrencyStamp`) jest jedyną ochroną, dopóki pola domeny leżą w tym wierszu.
  - Decyzję kodujemy w ACL: pola domeny wychodzą z wiersza Identity. Warstwa API nie potrzebuje już o tym wiedzieć.
  - *Źródło:* repozytorium `dotnet/aspnetcore`, `UserStoreBase` / `UserStore<TUser>.UpdateAsync`. Zachowanie opisuje też komentarz `Services/ProfileService.cs:56-61`. Przed implementacją trzeba to potwierdzić w docs (Context7) dla wersji 10.0.14.
- **Kiedy powstaje profil?** Przy rejestracji przez `MapIdentityApi`. Endpoint jest biblioteczny, więc nie ma w nim hooka. Są dwie opcje:
  - (a) adapter tworzy profil leniwie przy pierwszym zapytaniu `ICurrentUser`, przez `INSERT … ON CONFLICT DO NOTHING`;
  - (b) własny `/register` owijający `UserManager.CreateAsync`.
  - **Rekomendacja: (a).** Nie rusza endpointów Identity, a wszystkie zapisy profilu i tak idą przez `ProfileService`.

## Krok 5. Dowód izolacji i porównanie przed/po

**Co dotyka wymiana Identity na Keycloak lub OAuth po refaktorze:**
- `Auth/`: inny `ICurrentUser` (claim `sub` z JWT/OIDC), inny provisioning (profil przy pierwszym logowaniu) i zniknięcie `MapIdentityApi`;
- `AppDbContext`: dziedziczenie po `DbContext` zamiast `IdentityDbContext` i migracja usuwająca tabele `AspNet*`;
- SPA: tylko ekran logowania (przekierowanie do dostawcy), bez zmian w mapowaniu błędów domeny.

**Czego wymiana nie dotyka:** `UserProfiles` i jej FK, `Services/` (wszystkie 13 miejsc `db.Users` przechodzi na `db.Profiles`), 18 handlerów (znają tylko `ICurrentUser`), kontrakty w `Contracts/`, SPA poza modułem `auth`.

| miejsce | przed | po |
|---|---|---|
| 18 handlerów w 6 plikach | `UserManager<AppUser>` + `GetUserId(ClaimsPrincipal)` | `ICurrentUser.Id` |
| `ProfileService.cs:56-61,70,90,95` | rotacja `ConcurrencyStamp` + komentarz o wnętrzu Identity | zwykły `ExecuteUpdate` na `UserProfiles`; brak wiedzy o Identity |
| `MatchRecomputeTrigger.cs:36-37` | stempel w wierszu Identity, bez rotacji (D-09) | stempel w `UserProfiles`; Identity nie może go cofnąć |
| `UserRowLockExtensions.cs:25` | `"AspNetUsers"` | `"UserProfiles"` |
| `MatchService`, `FriendsService`, `ConversationService`, `MatchRecoverySweep`, `MatchPending` | `db.Users` (encja Identity) | `db.Profiles` (`UserProfile`); `IsComplete` zamiast kopii predykatu |
| `auth.service.ts:16-22,127-129` | kody `IdentityError` | (faza 5) kody domeny z `AuthErrorTranslator`, np. `password_too_short`, `email_taken` |
| `AppDbContext.cs` 10 × `HasOne<AppUser>()` | FK do konta Identity | FK do `UserProfile` |

UI dostaje gotowe dane domenowe (`ProfileResponse`, `MatchResponse`), tak jak dziś. Z rzeczy Identity zostaje w UI wyłącznie moduł `auth`.

## Krok 6. Weryfikacja i plan

**Kryterium sukcesu (grep):**

```
rg -l "Microsoft\.AspNetCore\.Identity|IdentityUser|UserManager<|SignInManager<|ConcurrencyStamp|AspNetUsers" --glob "*.cs" --glob "!**/Migrations/**" --glob "!tests/**" .
```

- **Dziś** grep zwraca 21 plików (sprawdzone przy `b351ac4`). 11 z nich zna Identity w kodzie: `Data/AppUser.cs`, `Data/AppDbContext.cs`, 7 plików `Endpoints/` (Auth, Conversations, Friends, Matches, Profile, WatchedMovies, Watchlist), `Services/ProfileService.cs` i `Services/UserRowLockExtensions.cs`. Pozostałe 10 zna go tylko w komentarzach („AspNetUsers.Id”, „no ConcurrencyStamp rotation”): `Data/Match.cs`, `Friendship.cs`, `Message.cs` oraz 7 plików `Services/`.
- **Po refaktorze:** tylko `Auth/*` i `Data/AppDbContext.cs`. Komentarze „AspNetUsers.Id” zmieniamy na „id konta”.
- **SPA:** `rg "DuplicateUserName|PasswordTooShort" ClientApp/src` daje 0 po fazie 5.

**Plan faz** (konwencja projektu: `/10x-new` → `/10x-plan` → `/10x-implement`, jeden PR na grupę, testy HTTP-level najpierw):

| faza | co | weryfikacja |
|---|---|---|
| 0 | Test charakteryzujący D-09: zapis Identity (`/api/auth/manage/info`) po stemplu nie cofa `MatchesRequestedAt`. Dziś pada albo jest niedeterministyczny, więc oznaczamy go jako znany błąd | auto (Testcontainers) |
| 1 | Port `ICurrentUser` i adapter claimowy; podmiana 18 handlerów. Bez zmian schematu | auto: cała suita zielona; grep `UserManager<` daje 0 poza `Auth/` |
| 2 | Migracja addytywna: tabela `UserProfiles` (PK=FK do konta), kopia danych, lazy provisioning. Stare kolumny zostają (reguła `lessons.md`: migracje wstecznie kompatybilne) | auto + migracja na kopii bazy |
| 3 | Serwisy przechodzą z `db.Users` na `db.Profiles`; blokada i stemple na `UserProfiles`; usunięcie rotacji `ConcurrencyStamp`; FK przepięte. Test z fazy 0 robi się zielony | auto: test D-09 zielony, testy wyścigu stempli zielone |
| 4 | `AppUser` bez pól domenowych, przeniesiony do `Auth/`; druga migracja usuwa stare kolumny (osobny deploy) | grep: kryterium sukcesu spełnione |
| 5 (opcja) | `AuthErrorTranslator`: domenowe kody błędów rejestracji; SPA mapuje kody domeny | auto: spec `auth.service` + e2e rejestracji |

**Koszt:** około 3 sesji. Zmiana schematu jest dwuetapowa i potrzebuje dwóch deployów.

**Ryzyka:**
- przepięcie 10 FK na dużej tabeli (przy obecnej skali pomijalne);
- lazy provisioning musi być idempotentny przy 2 maszynach (stąd `ON CONFLICT DO NOTHING`).

**Mniejsza alternatywa:** jeśli zmiana schematu jest za droga, sama faza 1 i rotacja `ConcurrencyStamp` w `MatchRecomputeTrigger` zamykają D-09 (ranking #3 w destylacji). Identity zostaje wtedy jednak w wierszu domeny.

### #2 Npgsql: mały ACL (nie wybrany)

- `Data/DbErrors.cs` z `IsUniqueViolation(Exception)` i `IsForeignKeyViolation(Exception)` zastępuje 9 miejsc w 5 serwisach i usuwa duplikat helpera.
- Wyszukiwanie `ILike` przechodzi z endpointów do serwisów.
- Kryterium: `rg -l "using Npgsql|PostgresException" Services Endpoints` daje 0.
- Surowy SQL dialektu (blokada, upsert) zostaje świadomie: to decyzja o poprawności współbieżnej, nie przeciek.

## Podsumowanie

Najgorzej przeciekającą zależnością jest ASP.NET Core Identity. Występuje w 5 warstwach (Data, Services, Endpoints, SPA, testy), w około 50 miejscach i w 11 plikach produkcyjnych C#, które znają go w kodzie. Encja domenowa `AppUser` dziedziczy po `IdentityUser` i trzyma profil oraz stemple przeliczenia w wierszu, który Identity nadpisuje w całości. To już spowodowało realny błąd (D-09) i wymusza wiedzę o `ConcurrencyStamp` w serwisach, przy czym dwa serwisy podjęły w tej sprawie sprzeczne decyzje. Dokumenty zostawiają Keycloak i OAuth jako drogę na przyszłość, a kod by jej dziś nie zniósł. Projekt ACL wyprowadza pola domeny do własnej encji `UserProfile`, wprowadza wąski port `ICurrentUser` zamiast 18 wywołań `UserManager.GetUserId` i zamyka bibliotekę w katalogu `Auth/` plus szwie `AppDbContext`. Kryterium sukcesu sprawdza się jednym grepem: z 21 plików (11 w kodzie) zostaje `Auth/*` i `AppDbContext.cs`. Npgsql to drugi, mniejszy przeciek, który rozwiązuje jeden helper w `Data/`.
