# AI working journal

| Time | What I asked | What AI gave | Decision | Why |
|------|--------------|--------------|----------|-----|
| 2026-11-29 | Planning: help me plan the architecture and draft my first instruction message (Claude chat). | A plan for the architecture and a draft instruction message. | I reviewed every decision and chose C#. I added my own rules: failure tests, no over-engineering, no guessing. | I sign off every line, so I must be able to defend each decision. |
| 2026-11-29 | Draft a CLAUDE.md with the project rules. Show it to me before saving. | A draft and 5 questions before saving. It caught an ambiguity in my status flow (could a claim settle from AwaitingInfo?). | Settle and reject from UnderReview only. .NET 10. Policy holds market, type and currency. No database tests. A closed-claims count in the workload report for team performance. | The AI asked me instead of guessing. I made each choice myself. |
| 2026-11-29 | Use a Co-Authored-By trailer in commits. | Commit commands with the trailer. | Override: no Co-Authored-By trailer. | AI usage is documented in this journal instead. |
