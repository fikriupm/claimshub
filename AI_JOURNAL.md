# AI Working Journal

| Date | What I asked | What AI gave | Decision | Why |
|---|---|---|---|---|
| 2026-11-29 | Break down the brief into entities, user journeys and a backend-first plan | User journeys, entities, one-service design, REST vs Kafka split | Accepted, chose C#/.NET | Fits a 2–3 hour sprint; I can explain every part |
| 2026-11-29 | Draft CLAUDE.md with project rules | Draft + 5 questions | Answered each question myself | AI caught an unclear status rule; I chose settle/reject from UnderReview only, .NET 10, no DB tests |
| 2026-11-29 | Step 1: minimal APIs or controllers? | Recommended minimal APIs | Accepted | .NET 10 default, less code; one route group per module |
| 2026-11-29 | Step 3: how should Claim methods report a broken rule? | Two options: exception + error kind, or a result object. Recommended the exception mainly for "less code" | Chose the exception, for a different reason: the entity must never reach an invalid state, even if a caller forgets a check. Added rules: check all rules before any change, a failed call leaves the claim unchanged, 500 with a generic message for unexpected errors, input shape stays in AddValidation | Claims carry money and legal decisions, so correctness comes first. Added a CLAUDE.md rule: "less code" is only a tie-breaker. 48 tests pass; the AI broke 2 rules on purpose to prove the tests catch them |
