# Status certyfikacji 10xDevs — termin 6.12.2026

Stan na: 2026-11-30 wieczór. Źródło: repo (`main` @ `73a11d7`, po merge PR #7), sesje z 3–4.11, 21.11 i 30.11.

## Podsumowanie
| Odznaka | Status | Brakuje |
|---|---|---|
| 10xBuilder | gotowy | notka o końcu darmowego okresu Fly; formularz |
| 10xChampion | dowody w repo | 3 screenshoty; formularz |
| 10xArchitect | 3 z 4 artefaktów | `context/domain/` + glossary; `architect-report.md` |

Termin 1 (4.11, z wyróżnieniem) minął. Cel: **6.12.2026**, rezerwa 10.01.2027. Oddanie planowane na 3.12.

## Potwierdzone (30.11, posty na Circle)
- Do 30.11 nie wysłano żadnego formularza, więc wszystkie 3 odznaki są nadal możliwe.
- Oba formularze (Builder oraz Architect/Champion) muszą trafić w tym samym oknie, ale nie muszą być wysłane tego samego dnia.
- Publiczny URL jest wymagany tylko do wyróżnienia. Repo może być prywatne.
- Champion: wystarczy jeden projekt z M5. Mamy pipeline code review (M5L2–L3), czyli 3 zrzuty. Rejestru artefaktów (M5L4) nie trzeba.
- Ocena trwa do 2 tygodni po terminie. Jeśli trzeba coś poprawić, prowadzący sami się odezwą i poproszą o ponowne przesłanie.
- Zadania Architect i Champion można robić na projekcie z Buildera.

## Zrobione
- Builder: `prd.md`, `roadmap.md`, `infrastructure.md`, `test-plan.md`, logowanie, CRUD, scoring dopasowań, test E2E Playwright.
- Champion: `ci.yml`, `impl-review.yml`, 7 zmergowanych PR-ów. Agent code review komentuje każdy PR (PR #1: APPROVED, 3 observations; PR #4–#7: APPROVED).
- Architect:
  - `context/map/repo-map.md` (4.2)
  - `match-flow-analysis/research.md` zweryfikowany ast-grepem (4.3)
  - `refactor-opportunities` (4.4): ranking w `research.md`, `plan.md` + plan-review, **cała implementacja w 4 PR-ach** (zmiany wykraczają poza wymóg „tylko plan”):
    - PR A #4: guard tests
    - PR B #5: stamp w transakcji + row lock
    - PR C #6: `TimeProvider` + zegar DB
    - PR D #7: wspólny predykat pending + recovery sweep przy starcie
  - Każdy z tych PR-ów ma zielone CI i impl-review APPROVED. 154/154 testów.
- Sekret GitHub `ANTHROPIC_API_KEY` dodany.

## Zostało
1. `/10x-domain-distillation` → `context/domain/domain-distillation.md` + `glossary.md`; niezmiennik/agregat i ACL (prompty z 4.5) — 1,5–2 h
2. `context/architect-report.md` + sekcja „Decyzje, które należą do mnie” własnymi słowami — 1–1,5 h
3. PR z artefaktami 1–2 do `main`, merge — 15 min (gałąź `architect` jest nieaktualna; praca idzie przez osobne gałęzie do `main`)
4. 3 screenshoty Championa (`ci.yml`, logi `impl-review.yml`, komentarz agenta na PR) do `certyfikacja/` — 30 min (są tam tylko 2 testowe zrzuty z 3.11)
5. Ręczny test 8.5 (`refactor-opportunities`: restart `dotnet run` przy użytkowniku pending w DB) + commit odhaczeń 8.6 w `plan.md` — 15 min
6. Formularze Baserow (oba) — 20–30 min
7. Opcjonalnie: hosting Render + Neon (+1–1,5 h); Fly.io nie był obowiązkiem

**Razem: ok. 3–4,5 h.**

## Harmonogram
| Data | Zakres |
|---|---|
| 1.12 (pn) | Punkt 1 (domena) + szkic raportu (punkt 2) |
| 2.12 (wt) | Lektura raportu i własna sekcja decyzji; punkty 3–5. Go/no-go 20:00 |
| 3.12 (śr) | Oba formularze |
| 4–6.12 | Bufor na pytania i poprawki (termin 6.12, 23:59) |

## Ryzyka
- Recenzent może oczekiwać śladu wdrożenia („wdrożenie na chmurę” w opisie Buildera) → dowody: `infrastructure.md`, `deploy-plan.md`, zielone runy Fly z 3.11, notka o końcu darmowego okresu.
- Raport Architecta musi być własny i do obrony, nie wygenerowany jednym promptem.
- Screenshoty bez danych wrażliwych (konto `demo-*`).

## Następny krok
`/clear` → `/10x-domain-distillation`.
