# Plan certyfikacji 10xDevs — termin 6.12.2026

Utworzono: 2026-11-21. Termin docelowy: **6.12.2026 do 23:59** (termin 2; bez wyróżnienia, wszystkie 3 odznaki możliwe). Rezerwa: 10.01.2027.
Projekt: MovieDate (branch `architect`). Wymagania: `lekcje/wymagania na *.txt`.

> **Aktualizacja 2.12:** pełna lista pól formularzy i zadań jest w `report-status.md`. Nowe: formularz Builder wymaga 4 screenshotów, a oba formularze wymagają komentarza.

## Zasady
- Jedno zgłoszenie, bez dorzucania odznak później.
- Potwierdzone: nie wysłano jeszcze żadnego formularza. Oba formularze w tym samym oknie (nie muszą być tego samego dnia).
- Między krokami `/clear`; artefakty na dysku niosą kontekst.
- Fly.io nie jest wymagany. Publiczny URL opcjonalny.

## Kolejność odznak (3 zlecenia)

### 1. 10xBuilder — dokończenie i zgłoszenie
| Krok | Czas | Kto |
|---|---|---|
| Sprawdzić listę obowiązkowych punktów (`wymagania na 1.builder.txt`) vs repo | 15 min | agent |
| Dopisać do zgłoszenia, że darmowy okres Fly się skończył, app działa lokalnie (`docker compose up`); dowód: `infrastructure.md`, `deploy-plan.md`, zielone runy Deploy to Fly.io (ost. 3.11) | 10 min | Ty |
| (opcjonalnie) hosting Render + Neon, aktualizacja `tech-stack.md`/`roadmap.md` | 1–1,5 h | agent + Ty |
| 4 obowiązkowe screenshoty (po zalogowaniu, funkcja 1, funkcja 2, zielony test) + opcjonalnie logowanie | 30 min | Ty / agent |
| Komentarz do formularza (kulisy, decyzje, wyzwanie, wrażenia) | 20 min | Ty |
| Formularz Builder (Baserow) | 10–15 min | Ty |

### 2. 10xChampion — dowody
| Krok | Czas | Kto |
|---|---|---|
| Screenshot 1: pipeline `ci.yml` z jobem | 5–10 min | Ty |
| Screenshot 2: logi joba code review (`impl-review.yml`) | 5–10 min | Ty |
| Screenshot 3: komentarz agenta na PR #1 | 5–10 min | Ty |
| Komentarz do formularza Architect/Champion (wspólny) | 20 min | Ty |
| Dane wrażliwe: konto `demo-*` po `scripts/cleanup-test-users.sql` | — | Ty |

### 3. 10xArchitect — brakujące artefakty
| Krok | Czas | Kto |
|---|---|---|
| 3a. `/10x-plan` dla `refactor-opportunities` (wybór z rankingu C1+C2 → C5 → C3; tylko plan) + `/10x-plan-review` | 45–60 min | agent, Ty wybierasz |
| 3b. `/10x-domain-distillation` → `context/domain/` + `glossary.md`; potem niezmiennik/agregat i ACL (prompty z 4.5) | 1,5–2 h | agent, Ty weryfikujesz grepem |
| 3c. `context/architect-report.md` (prompt z 4.5), lektura krytyczna, sekcja „Decyzje, które należą do mnie” własnymi słowami | 1–1,5 h | agent + Ty |
| 3d. Commit, PR, merge do `main` (artefakty widoczne w publicznym repo) | 15 min | agent |

### Zgłoszenie
- Formularz Builder: https://baserow.io/form/qLhT0rk5CjUTJJC-0ZkqdOs3M5Ae7hqrVptzox75R2M
- Formularz Architect/Champion: https://baserow.io/form/Nht4zggvrLgHUE1__yPugj6gLbob449ETNTe9kehLA8
- Czas na oba: 20–30 min.

## Harmonogram (aktualizacja 30.11): oddanie 3.12, 4–6.12 na pytania
| Data | Zakres | Gotowe, gdy |
|---|---|---|
| **30.11 (pn)** | 3a `/10x-plan` dla `refactor-opportunities` + `/10x-plan-review`; start 3b `/10x-domain-distillation` | `plan.md` istnieje; `context/domain/domain-distillation.md` + `glossary.md` |
| **1.12 (wt)** | Dokończyć 3b (prompty z 4.5: niezmiennik/agregat, ACL); 3c szkic `architect-report.md` | Komplet 4 artefaktów + szkic raportu |
| **2.12 (śr)** | Raport: sekcja 6 i skrót do 2 stron; PR `architect-domain-report` → `main`; 7 screenshotów; komentarze. **Go/no-go 20:00** | Wszystko w `main`; screenshoty w `certyfikacja/` |
| **3.12 (czw)** | Wysłanie obu formularzy Baserow | Oba potwierdzenia |
| 4–6.12 | Bufor na pytania i poprawki (termin 6.12, 23:59) | — |

Hosting demo (Render + Neon) pomijamy — w zgłoszeniu notka o końcu darmowego okresu Fly. Fallback: termin 3 (10.01.2027).

Zostało ok. 3–4 h (szacunek z 2.12).
