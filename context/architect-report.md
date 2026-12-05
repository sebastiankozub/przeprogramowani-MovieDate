---
title: Raport architektoniczny — moduł 4 (10xArchitect)
created: 2026-12-01
status: final
sources:
  - context/map/repo-map.md (L2)
  - context/changes/match-flow-analysis/research.md (L3)
  - context/changes/refactor-opportunities/research.md, plan-brief.md, plan.md (L4)
  - context/domain/domain-distillation.md, context/domain/glossary.md, context/domain/03-anti-corruption-layer.md (L5)
---

# Raport architektoniczny — MovieDate

## 1. Opisany projekt

Wszystkie artefakty (L2–L5) powstały na jednym repozytorium: **MovieDate** (`sebastiankozub/przeprogramowani-MovieDate`). To MVP aplikacji randkowej, która łączy ludzi według gustu filmowego i odległości.

- **Stack:** ASP.NET Core 10, PostgreSQL, Angular, testy xUnit i Playwright, GitHub Actions, Fly.io.
- **Skala w chwili mapowania:** 77 commitów w 3 dni, jedna osoba z agentem, 7 obszarów biznesowych, 55 plików C# i 24 pliki TypeScript w grafie zależności.

## 2. Mapa projektu (L2)

- **Oceny filmów** to pierwsza strefa ryzyka. Mają najwięcej uwag z review agenta, a inne funkcje musiały poprawiać leżący tu kod wyszukiwania.
- **Dopasowania** to druga strefa. Są sercem produktu i czytają dane pięciu obszarów, a nigdy nie przeszły review. Mapa pyta: kod czysty czy niezbadany?
- **Przeliczanie dopasowań** jest do obserwacji. Uruchamiało się z 7 miejsc, a kolejka zadań żyje tylko w pamięci aplikacji.
- **Ukryte powiązanie:** lista dopasowań decyduje też, kto może dodać kogo do znajomych i z kim pisać.
- **Niewiadome:** czy zadania giną po restarcie lub na dwóch serwerach, czy każdy zapis uruchamia przeliczenie i czy zmiana listy wpływa na dostęp do rozmów.

## 3. Analiza ficzera (L3)

Zbadana została droga od zapisu do listy dopasowań, bo przecina obie strefy ryzyka i odpowiada na te trzy pytania.

**Jak działało przed refaktorem.** Użytkownik ocenia film, zmienia listę „do obejrzenia” albo miasto. Aplikacja zapisuje zmianę, a potem osobno oznacza jego listę jako nieaktualną i dodaje go do kolejki. Proces w tle przelicza dopasowania i zapisuje je od razu dla obu osób. Przeglądarka pyta, czy lista jest gotowa, i ją pobiera.

**Dług techniczny:**
1. **Zmiana mogła zginąć po cichu.** Zapis i oznaczenie listy były dwoma krokami. Awaria między nimi zostawiała starą listę bez śladu błędu.
2. **Łatwo było zapomnieć o przeliczeniu.** Każdy punkt wejścia API musiał je zlecić sam. ast-grep potwierdził: 7 wywołań w 3 plikach API i 0 w warstwie logiki.
3. **Po restarcie nikt nie kończył zaległej pracy.** Lista czekała, aż użytkownik sam ją otworzy.

ast-grep sprawdził 15 twierdzeń o kodzie. Żadne nie zostało obalone, trzy wymagały doprecyzowania. Poprawione zostały też błędne numery linii z pierwszego szkicu.

## 4. Plan refaktoryzacji (L4)

Z ośmiu kandydatów (C1–C8) do planu weszły trzy grupy:
1. **C1+C2:** zapis i oznaczenie listy w jednej transakcji, a przeliczenie zlecane w warstwie logiki.
2. **C5:** jedno źródło czasu, żeby było wiadomo, co stało się wcześniej.
3. **C3:** przy starcie aplikacja sama dokańcza zaległe przeliczenia.

**Docelowy kształt:** albo zapisuje się wszystko, albo nic. Do kolejki użytkownik trafia dopiero po udanym zapisie. Blokada jego wiersza w bazie pilnuje, żeby przeliczenie nie wyprzedziło niedokończonego zapisu.

**Czego świadomie nie robimy:**
- **C4:** ponawiania prób w procesie w tle, bo robią to start aplikacji i sprawdzanie statusu listy.
- **C6:** zmiany zasad dostępu do rozmów, bo to pytanie o domenę.
- **C7:** przepisania zapytania zapisującego pary, bo pilnuje go test.
- **C8:** generowanego klienta API, bo nie widać rozjazdów.

| Faza | Co zmienia | Weryfikacja |
|---|---|---|
| 1 | Testy chroniące obecne zachowanie (PR #4) | auto |
| 2 | Testy brakujących przypadków (PR #5) | auto |
| 3 | Rozdzielenie odpowiedzialności i blokada wiersza (PR #5) | auto |
| 4 | Logika sama zleca przeliczenie (PR #5) | auto; ręczny 4.5 nieodhaczony |
| 5 | Wspólny zegar w aplikacji (PR #6) | auto |
| 6 | Czas z bazy dla oznaczeń (PR #6) | auto |
| 7 | Jedna definicja „lista nieaktualna” (PR #7) | auto |
| 8 | Dokańczanie zaległości przy starcie (PR #7) | auto; ręczny 8.5 nieodhaczony |

Wszystkie 4 PR-y są zmergowane, z zielonym CI i review agenta z wynikiem APPROVED. Dwa ręczne testy, 4.5 i 8.5, są w planie nieodhaczone.

## 5. Domena wg DDD (L5)

**Wspólny język** (pełny w `glossary.md`):
- **match pair (para):** dwie osoby dopasowane do siebie, z jednym wspólnym wynikiem.
- **match list (lista):** pary widziane oczami jednej osoby.
- **compatibility score (wynik):** do 50 punktów za gust i do 50 za bliskość.
- **pending (nieaktualna):** lista starsza niż ostatnia istotna zmiana.
- **pair gate (bramka):** rozmowa wymaga dopasowania i znajomości w dowolnym kierunku.

**Najważniejsze rozjazdy między modelem a kodem:**
- **D-01:** „match” znaczy w dokumentach raz parę, a raz wpis na liście.
- **D-08:** każdy zalogowany może na produkcji ręcznie uruchomić przeliczenie.
- **D-09:** zapis konta może cofnąć świeże oznaczenie nieaktualnej listy.
- PRD jest nieaktualny w 6 miejscach. Po decyzjach zostało 6 rozjazdów do naprawy w kodzie i 3 w dokumentach.

**Niezmiennik #1:** jeśli A jest dopasowane do B, to B do A, z tym samym wynikiem (R-03). Agregatem jest **para dopasowania**. Dziś pilnuje tego jedno zapytanie SQL, a baza sama tego nie wymusza. Na tej regule opiera się prywatność wiadomości. Będzie gotowe, gdy test pokaże, że nie da się zapisać tylko połowy pary.

**Anti-Corruption Layer:** najmocniej przecieka **ASP.NET Core Identity**, biblioteka do kont i logowania. Sięga 5 warstw i 11 plików C#. Dane profilu leżą w jednym wierszu z danymi logowania, stąd D-09. Plan, jeszcze niewdrożony: osobny profil użytkownika, wąski interfejs „kto jest zalogowany” i reszta Identity zamknięta w folderze `Auth/`. Sukces: wyszukiwanie typów Identity znajduje je tylko tam i w `AppDbContext.cs`.

## 6. Moje Decyzje

- **Plan.** Agent zaproponował ranking 8 kandydatów. Ja zdecydowałem, że C1 i C2 powinny iść razem. Kolejność jaką ustaliłem: atomowość -> zegar -> sweep. Pracę podzieliłem na 4 małe PR-y z guard testami przed refaktoringiem
- **Sweep na starcie.** Na pytanie z roadmapy, czy wystarczy „wyleczy się przy następnym zapisie albo wejściu”, odpowiedziałem: nie wystarczy, potrzebny jest sweep.
- **Zakres.** Lekcja wymagała tylko planu. Zdecydowałem się wdrożyć całość, a ręczne testy zostawiłem na koniec.
- **Decyzje domenowe.** Agent zostawił kilka decyzji otwartych do mojego rozstrzygnięcia:
  - match to symetryczna para (Q-01);
  - ~10 s świeżości dotyczy tylko osoby, która zapisała; sygnał „lista się zmieniła” odłożyłem (Q-02);
  - przeliczenie na żądanie tylko poza produkcją (Q-03);
  - bez rate limitingu na MVP (Q-04);
  - film ulubiony i na obu watchlistach liczy się do obu sygnałów (Q-06).
- **Czego nie przyjąłem od agenta.** Odrzuciłem oznaczanie drugiej strony pary jako pending, bo prowadzi do kaskady przeliczeń. Odrzuciłem też retry w workerze, generowany klient TS i wymagane checki CI.
