# Sources: documents

- documents: 2 requirements, 15 narrative (roadmap + 8 archived changes + 6 open change folders), 3 reference, 6 engineering

## Domain documents
| path | kind | what it is about |
|---|---|---|
| `context/foundation/prd.md` | requirements | product requirements: vision, persona, success criteria, user story, functional and non-functional requirements, business logic, access control, non-goals |
| `context/foundation/shape-notes.md` | requirements | discovery notes the PRD was written from, including discussed counter-arguments |
| `context/foundation/roadmap.md` | narrative | milestone and slice plan (S-01..), each slice with outcome, refs, unknowns and status |
| `context/archive/2026-11-0*-*/` (8 folders: `change.md`, `plan.md`, `plan-brief.md`, some `research.md`, `reviews/`) | narrative | archived per-feature changes: postgres connection, register/login, rating watched movies, want-to-watch list, home city, ranked match list, async match recompute, first message to friend |
| `context/changes/*/` (6 folders) | narrative | open changes: bootstrap verification, testing rollout (2), CI quality gates, match-flow analysis (research), refactor-opportunities (research + plan) |
| `CLAUDE.md` | reference | agent instructions; describes architecture and points to the foundation documents |
| `README` | reference | none found at the repository root |
| `Data/Seed/movies.json`, `Data/Seed/cities.json` | reference | seeded catalogs (business data: movies, Polish cities) |
| `context/foundation/tech-stack.md` | engineering | chosen stack, deployment, and recorded database/auth/recompute decisions |
| `context/foundation/stack-assessment.md` | engineering | agent-friendliness assessment and module-layout rule |
| `context/foundation/infrastructure.md`, `context/deployment/deploy-plan.md` | engineering | hosting research and deployment log |
| `context/foundation/test-plan.md`, `context/foundation/test-stack.md` | engineering | risk-based test rollout and test tooling |
| `context/foundation/lessons.md` | engineering | team lessons (rules for migrations and user identity) |

## Product goals
- Vision — `context/foundation/prd.md:20`: "Singles browsing typical dating apps (Tinder, Bumble) match on photos and short bios, with no mechanism to filter for shared taste in film — leading to matches that fizzle at \"we have nothing to talk about.\""
- Insight — `context/foundation/prd.md:22`: "movie taste — what someone has watched, rated highly, and wants to watch — is a stronger predictor of compatibility than a curated photo set or a one-line bio."
- Persona — `context/foundation/prd.md:26`: "Singles broadly, using the app to find romantic/social connections — with the product's positioning and matching signal specifically appealing to and rewarding people who are fans of film and cinema"
- Primary success — `context/foundation/prd.md:31`: "A user can register/log in, add watched movies with ratings and a \"want to watch\" list, set their city, request a match, add a matched user as a friend, and exchange at least one message with them — end to end, without errors."
- Secondary success — `context/foundation/prd.md:34`: "The match request returns more than one ranked candidate, not just a single result, so the user has a real choice."
- Guardrails — `context/foundation/prd.md:37-38`: exact location never shown, only city level; messages visible only between two users who have matched and been added as friends.
- Non-goals — `context/foundation/prd.md:94-98`: no external movie catalog API, Poland-only locations, no moderation, no scheduled daily matching (recompute triggered only by the user's own movie-list writes), no real-time chat.

## Change goals
- Each archived change's `change.md`/`plan.md` states the goal of one slice (e.g. async recompute, first message). These are not used to judge the Core.
- `context/changes/refactor-opportunities/` states refactoring goals (recompute request, clock, pending predicate, recovery sweep) — engineering, not product.

## Limitations
- No root README and no standalone glossary; the PRD and roadmap carry the language.
- Documents are in English; UI copy and some commit/plan prose are Polish. Terms stay in the language each source uses.
