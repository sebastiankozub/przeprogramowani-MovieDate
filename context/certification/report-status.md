# Status certyfikacji 10xDevs: termin 6.12.2026, 23:59

Stan na: **2026-12-02**. Sprawdzone w Chrome: 3 posty na Circle z komentarzami, oba formularze Baserow (bez wysyłania), lekcje M4L1, M4L5 i fragment M5L2 na platformie. Repo: `main` @ `73a11d7`.

## Podsumowanie
| Odznaka | Praca | Brakuje do wysłania |
|---|---|---|
| 10xBuilder | gotowa | **4 obowiązkowe screenshoty**, komentarz, formularz |
| 10xChampion | gotowa | 3 screenshoty, komentarz, formularz |
| 10xArchitect | raport w szkicu | sekcja 6 własnymi słowami, skrót do 2 stron, commit + merge, formularz |

## Co zostało

### A. Architect (najpierw, bo to jedyna niedokończona praca)
- [ ] Sekcja 6 raportu: **3–5 zdań** własnymi słowami (co podpowiedziało AI, co rozstrzygnąłem i dlaczego). Teraz jest tam szkic agenta.
- [ ] Skrócić raport do **maks. 2 stron**. Ma ok. 1280 słów, więc prawdopodobnie wychodzi ponad 2 strony; sprawdzić w PDF.
- [ ] Zmienić `status: draft` i usunąć dopisek „SZKIC”.
- [ ] Zalecane: `context/domain/02-invariant-aggregate-refactor.md`. M4L5 zad. 2 wymienia ten plik, a go nie ma. Niezmiennik i agregat są opisane w `domain-distillation.md`. Regulamin i formularz wymagają tylko „notatek o domenie”.
- [ ] Commit `architect-report.md` i `03-anti-corruption-layer.md`, push `architect-domain-report`, PR, merge do `main`. Gałąź nie jest wypchnięta, więc recenzent nie widzi `context/domain/`.
- [ ] Raport jako plik do wgrania (formularz nie podaje formatu; PDF lub MD).

### B. Screenshoty (7 sztuk, do `certyfikacja/`, katalog poza gitem)
Builder, konto `demo-*`:
- [ ] B1 ekran po zalogowaniu (**obowiązkowy**)
- [ ] B2 funkcja 1, np. ocena filmu (**obowiązkowy**)
- [ ] B3 funkcja 2, np. lista dopasowań (**obowiązkowy**)
- [ ] B4 zielone testy, np. Playwright (**obowiązkowy**)
- [ ] B0 ekran logowania (opcjonalny, ale łatwy)

Champion:
- [ ] C1 pipeline z widocznym jobem: run `Impl Review` 46481823762 (PR #7)
- [ ] C2 logi joba w trakcie kroku code review (ten sam run)
- [ ] C3 komentarz agenta na PR: PR #7 (APPROVED, 2 observations) albo PR #1 (3 observations)

### C. Teksty do formularzy (pisze właściciel)
- [ ] Komentarz Builder: kulisy, kluczowe decyzje, co się podobało, największe wyzwanie, wrażenia z kursu i 10xWorkflow. Dopisać, że darmowy okres Fly się skończył.
- [ ] Komentarz Architect/Champion: to samo plus wrażenia z modułów 4 i 5.

### D. Wysłanie
- [ ] Formularz Builder
- [ ] Formularz Architect/Champion, w tym samym oknie (do 6.12, 23:59)

### E. Nie blokuje
- Ręczne testy 4.5 i 8.5 w `refactor-opportunities/plan.md`. Raport mówi wprost, że są nieodhaczone.
- `workflow-10x.md`, commit według uznania.
- Hosting: URL jest opcjonalny.

## Pola formularzy (odczytane 2.12)

**Builder**: https://baserow.io/form/qLhT0rk5CjUTJJC-0ZkqdOs3M5Ae7hqrVptzox75R2M
| Pole | Wymagane | Wartość |
|---|---|---|
| Email, imię i nazwisko | tak | właściciel |
| Typ projektu | tak | „Własny projekt” (druga opcja: „Flashcards - Fiszki”) |
| Zgoda na promocję kursu | tak | decyzja właściciela; „nie” jest dozwolone i nie wpływa na wyróżnienie |
| Repozytorium GitHub | tak | https://github.com/sebastiankozub/przeprogramowani-MovieDate (publiczne) |
| Publiczny URL | nie | puste |
| Screenshot logowania | nie | B0 |
| Screenshot po zalogowaniu | tak | B1 |
| Screenshot funkcji 1 | tak | B2 |
| Screenshot funkcji 2 | tak | B3 |
| Screenshot działającego testu | tak | B4 |
| Załączniki niestandardowe | nie | puste, mają dostęp do repo |
| Komentarz | tak | C |

**Architect/Champion**: https://baserow.io/form/Nht4zggvrLgHUE1__yPugj6gLbob449ETNTe9kehLA8
| Pole | Wymagane (gwiazdka) | Wartość |
|---|---|---|
| Email, imię i nazwisko | tak | właściciel |
| Odznaka | tak | „Obie odznaki” (pokazuje dwa kolejne pola) |
| Raport architektoniczny (M4) | bez gwiazdki, ale to dowód | raport |
| Projekt Champion (M5) | bez gwiazdki, ale to dowód | „Pipeline CI/CD do review kodu (M5L2-3)” (pokazuje pole załączników) |
| Załączniki pipeline'u | bez gwiazdki, ale to dowód | C1, C2, C3 |
| Komentarz | tak | C |

## Zasady potwierdzone na Circle
- Wszystkie 3 odznaki są nadal możliwe. Wyróżnienie już nie (tylko termin 4.11). Rezerwa: 10.01.2027.
- Jeden termin dla całości; nic nie można dorzucić w następnym. Oba formularze w tym samym oknie, niekoniecznie tego samego dnia.
- Składać ukończone wersje. Jeśli praca wymaga poprawy, prowadzący poproszą o ponowne przesłanie. Ocena trwa do 2 tygodni po terminie.
- Publiczny URL to warunek wyróżnienia, nie certyfikatu (M. Ruta, 27.10).
- Operacja CRUD bez sensu w domenie może się nie pojawić (M. Ruta, 24.11). MovieDate ma pełny CRUD na ocenach filmów.
- Architect i Champion można robić na projekcie z Buildera. Champion: wystarczy jeden projekt, u nas pipeline.
- Projekt można rozwijać po wysłaniu, byle bez regresji.

## Lekcje
Moduły 4 i 5 są na platformie odhaczone w całości. Zadania praktyczne M4L5 i uwaga o Championie w M5L2 zgadzają się z kopiami w `lekcje/`. Pozostałych lekcji i filmów nie porównywano. Zadania z lekcji poza powyższymi (np. M3L5 audit, M5L3 promptfoo) nie występują w regulaminie ani formularzach.

## Dowody wymagań Buildera w repo
Logowanie: ASP.NET Identity. CRUD: `WatchedMoviesEndpoints` (GET/POST/PUT/DELETE). Logika: scoring dopasowań. Dokumenty: `prd.md`, `infrastructure.md`, `roadmap.md`. Testy: `test-plan.md` + `ClientApp/e2e/` (ryzyka #1 i #4).
