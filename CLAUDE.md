# CLAUDE.md: Claims platform (take-home assessment)

The brief is in `private/BRIEF.md`. `private/` is never committed.

## How we work
- I am a fresh graduate. Use simple words. Explain each technical term once, in one short sentence.
- Do one build step at a time.
- Warn me if a request is not in the brief or in this file.
- Never invent requirements. If the brief or this file is unclear, ask me.
- Label each assumption "ASSUMPTION:" and wait for me to confirm it.
- Do not state versions, package names, commands or APIs from memory.
  Check first: run a command, read the file, or check what is installed.
- After you write code, run `dotnet build` and `dotnet test`. Show the real output.
  Never say "this should work" without running it.
- After an endpoint change, run one curl check against the running app for each status
  code the step can return, including broken JSON. Keep it fast.
  If port 5150 is busy, run your check copy on port 5151 and leave the other app running.
  Stop only the process you started.
- If you do not know, say "I'm not sure" and tell me how we can check.
- When you give me options, recommend the one that is correct and best practice for this
  domain (insurance claims, money, legal decisions). "Less code" is only a tie-breaker,
  never the main reason. Explain the correctness reason first.
- Do not commit. At the end of each step:
  - Give me one git command. Use a single `-m` message only. Add no Co-Authored-By trailer.
  - Add your suggested row to `AI_JOURNAL.md` yourself. Show it to me and include it
    in the commit command. I tell you if I want a change.
  - Give "What this does" (max 5 plain bullets) and 1–2 "Questions the panel might ask"
    with short answers.
  - Stop and wait for "go".
- When you notice a missing rule, a repeated mistake, or a security or correctness risk,
  propose it as "GUARDRAIL PROPOSAL: <line> — Why: <one sentence>".
  Do not change CLAUDE.md until I say yes.
- Never use the hiring company's name or branding in code, data, docs or commits.
- Time: target 2–3 hours. Hard cap: 5 hours.
  - When I send a message, check the last commit time. If it is about 30 minutes ago, remind me.
  - When I tell you the elapsed time, compare it with the build order checkpoints.
    If I am behind, tell me what to cut.

## Tech stack (fixed)
| Part      | Choice                                                      |
|-----------|-------------------------------------------------------------|
| Backend   | C# / ASP.NET Core Web API, one service (modular monolith)  |
| .NET      | .NET 10 (LTS)                                               |
| Data      | EF Core + PostgreSQL                                        |
| Events    | Kafka with Confluent.Kafka                                  |
| Tests     | xUnit                                                       |
| Local run | docker compose                                              |
| Frontend  | Angular, only if time allows (step 9)                       |

## REST or Kafka
- REST: the user waits for the answer. All reads and all claim actions use REST.
- Kafka: side effects. Now that is notifications only.
- Only the Kafka consumer writes Notification rows.

## Login (fake) and access (real)
- The client sends the `X-User-Id` header.
- The server loads the user and the role from the database. It never trusts a role from the client.
- Every endpoint checks the role and the ownership on the server.
- Any officer can pick up an unassigned claim.
- Only the assigned officer can act on a claim after pick-up. Other officers get 403.
- A claimant who opens another person's claim gets 404, not 403.
  Why: 403 tells an attacker that the claim exists (OWASP A01).
- Officers can view any claim. Why: they read queued claims before pick-up.
- Every endpoint needs a known user (fallback policy: deny by default).
- Officer endpoints check the role before they load the claim,
  so a claimant cannot learn which claim IDs exist.
- Only officers can see the reports.

## HTTP status codes
| Code | When                                                        |
|------|-------------------------------------------------------------|
| 400  | Bad input                                                   |
| 401  | No `X-User-Id`, or unknown user                             |
| 403  | Wrong role, or not the assigned officer                     |
| 404  | Not found, or a claimant opens another person's claim      |
| 409  | Illegal status change, double pick-up, or closed claim     |
| 500  | Any unexpected error, with a generic message                |

## Errors
- Input shape checks (required fields, ranges, decimal places) use `AddValidation()`.
  They return 400 with all field errors.
- Business rules live in the Claim entity. A broken rule throws
  `ClaimRuleException(kind, message)`. It is only for business rules.
- Check order: access (401/403/404) first, then status (409), then business input rules (400).
  Why: a user without access learns nothing about the claim.
  `AddValidation()` shape checks run before the endpoint code. That is fine: they reveal no data.
- Each Claim method checks ALL rules before it changes anything.
  A failed call leaves the claim unchanged.
- One global handler maps `ClaimRuleException` to 400/403/404/409.
  Any other exception returns 500 with a generic message.
- Never show stack traces or internal details to the client. Log them on the server.

## Domain model
Entities: User (Claimant | Officer), Policy, Claim, ClaimStatusHistory,
InformationRequest, Notification.
- A Claimant has many Policies.
- A Policy has many Claims.
- A Claim has 0..1 assigned Officer.
- A Claim has many ClaimStatusHistory rows and many InformationRequests.
- Market, Type (Motor | Property), Currency and CoverageLimit live on Policy only.
  A Claim reads them through its Policy.
- All money fields use `decimal`, never `double`. Columns are `numeric(18,2)`.
  In step 5, money input with more than 2 decimal places returns 400,
  so Postgres never rounds silently.
- IncidentDate is a `DateOnly`. It may be at most UTC today + 1 day,
  so users ahead of UTC (Malaysia is UTC+8) can enter their today. Test it in step 3.
- All timestamps are stored in UTC.
- Enums are stored as text, not numbers. Why: if the enum order changes,
  stored numbers would point to the wrong status.
- IDs are `int`. Ownership checks protect against guessing.
- The schema is made with `EnsureCreated()`, not migrations.
  It does not update an existing schema. After an entity change, run
  `docker compose down` and `docker compose up -d`.
- Seed data: 2 claimants, 2 officers, and one Motor and one Property policy per market.
  There are 3 example markets: MY/MYR, SG/SGD, TH/THB.
- In step 8, add a few sample claims made through the Claim entity methods,
  so status history exists and the reports are not empty in a demo.

## README notes (write in step 10)
- The brief does not name the six markets. We seed 3 example markets.
- The coverage limits in the seed are example values.
- Our 3 currencies use 2 decimal places. Other currencies may differ.
- We use `EnsureCreated()` for this sprint. A real project would use EF migrations
  to version schema changes.
- The concurrency token (`xmin`) protects against two officers picking up
  the same claim at once. Explain it and how to check it by hand in Swagger.
- Saving to the database and publishing to Kafka is not atomic. If the app crashes
  between them, the event is lost. The fix is the outbox pattern (not built).
- If the consumer cannot handle an event, it retries it every 5 s and later events wait.
  A dead-letter topic (a place to park failed events) is not built.

## Claim status
Submitted -> UnderReview <-> AwaitingInfo
UnderReview -> Settled | Rejected
- Open: Submitted, UnderReview, AwaitingInfo. Closed: Settled, Rejected.
- No action can change a closed claim.
- From AwaitingInfo, the claimant must answer before the officer can settle or reject.
- Each status change writes one ClaimStatusHistory row.

| Action          | Who                   | From         | To           | Rule                       |
|-----------------|-----------------------|--------------|--------------|----------------------------|
| Submit claim    | Claimant (own policy) | -            | Submitted    |                            |
| Pick up         | Any officer           | Submitted    | UnderReview  | Claim has no officer yet   |
| Ask question    | Assigned officer      | UnderReview  | AwaitingInfo | Creates InformationRequest |
| Answer question | Claim owner           | AwaitingInfo | UnderReview  | Request is open            |
| Set reserve     | Assigned officer      | any open     | (no change)  | Amount >= 0                |
| Settle          | Assigned officer      | UnderReview  | Settled      | 0 < amount <= CoverageLimit |
| Reject          | Assigned officer      | UnderReview  | Rejected     | Reason is required         |

The officer can change the reserve while the claim is open.

## Features
Claimant: submit a claim, list my claims, view claim detail + timeline,
answer an information request, see my notifications.
Officer: see the unassigned queue, see my open assigned claims, pick up a claim, set a reserve amount,
ask the claimant a question, settle or reject.
Reports (officers only):
- Workload: per officer, open claims and closed claims (Settled + Rejected).
  One endpoint. The closed count is the "team performance" figure.
- Exposure: sum of reserves on open claims, grouped by market, type and currency.
  Never add amounts in different currencies.

## Tests
- Unit-test the domain rules only. No database tests in this sprint.
- Each rule has a happy-path test and failure tests:
  bad input, wrong role, illegal status change, double pick-up, closed claim.
- Double pick-up: unit-test "assign when already assigned -> conflict".
- Coverage limit: test settle at the limit (pass) and above the limit (fail).
- Incident date: UTC today + 1 passes, UTC today + 2 fails.
- Each failure test also proves the claim is unchanged:
  same status, same amounts, no new history row.
- The real race (two officers at the same time) is covered by an EF Core concurrency token.
  Explain it in the README. Check it by hand in Swagger.

## We will not build
Real auth, file uploads, payments, microservices, MediatR/CQRS, repository layers,
currency conversion, WebSockets, anything in the cloud.

## Code quality
- Follow standard ASP.NET Core, EF Core and xUnit conventions.
- Modular by feature: each module keeps its entity, endpoints and logic in its own folder.
  Modules talk through clear methods or Kafka events, never through each other's internals.
- Each module folder holds its entities, `<Module>Dtos.cs` and `<Module>Endpoints.cs`.
- Easy to maintain: clear names, small methods with one job, no magic numbers or strings,
  consistent error and response shapes.
- Reusable when real: extract shared code at the third repeat (Rule of Three).
  No speculative base classes, generic helpers or interfaces "for later".
- Repeatable: clone, `docker compose up -d`, `dotnet run`, `dotnet test` gives the same result.

## No over-engineering
- Add no layers, packages or features that I did not ask for.
- Use the DbContext directly. No repository layer.
- No AI slop: no hype words, no comments that repeat the code, no fake content.

## Build order
| Step | Work                   | Checkpoint                |
|------|------------------------|---------------------------|
| 1    | Setup                  |                           |
| 2    | Entities + seed data   | 0:45                      |
| 3    | Status rules + tests   |                           |
| 4    | Claimant endpoints     |                           |
| 5    | Officer endpoints      | 1:30                      |
| 6    | Information requests   |                           |
| 7    | Kafka + notifications  |                           |
| 8    | Reports                | 2:20                      |
| 9    | Angular (only if time) |                           |
| 10   | README + journal       | 2:45: stop and write docs |
