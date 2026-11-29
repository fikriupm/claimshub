# CLAUDE.md: Claims platform (take-home assessment)

The brief is in `private/BRIEF.md`. `private/` is never committed.

## How we work
- Do one build step at a time. At the end of each step, stop and wait for "go".
- Warn me if a request is not in the brief or in this file.
- Never invent requirements. If the brief or this file is unclear, ask me.
- Label each assumption "ASSUMPTION:" and wait for me to confirm it.
- Do not state versions, package names, commands or APIs from memory.
  Check first: run a command, read the file, or check what is installed.
- After you write code, run `dotnet build` and `dotnet test`. Show the real output.
  Never say "this should work" without running it.
- If you do not know, say "I'm not sure" and tell me how we can check.
- Do not commit. At the end of each step, give me one git command.
  Use a single `-m` message only. Add no Co-Authored-By trailer.
- At the end of each step, remind me to add an entry to the AI journal.
- Never use the hiring company's name or branding in code, data, docs or commits.
- Time: target 2–3 hours. Hard cap: 5 hours.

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
- Only officers can see the reports.

## HTTP status codes
| Code | When                                                        |
|------|-------------------------------------------------------------|
| 400  | Bad input                                                   |
| 401  | No `X-User-Id`, or unknown user                             |
| 403  | Wrong role, or not the assigned officer                     |
| 404  | Not found, or a claimant opens another person's claim      |
| 409  | Illegal status change, double pick-up, or closed claim     |

## Domain model
Entities: User (Claimant | Officer), Policy, Claim, ClaimStatusHistory,
InformationRequest, Notification.
- A Claimant has many Policies.
- A Policy has many Claims.
- A Claim has 0..1 assigned Officer.
- A Claim has many ClaimStatusHistory rows and many InformationRequests.
- Market, Type (Motor | Property) and Currency live on Policy only.
  A Claim reads them through its Policy.
- Seed data: 3 example markets: MY/MYR, SG/SGD, TH/THB.
  The brief does not name the six markets. Record this as an assumption in the README.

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
| Settle          | Assigned officer      | UnderReview  | Settled      | Amount > 0                 |
| Reject          | Assigned officer      | UnderReview  | Rejected     | Reason is required         |

The officer can change the reserve while the claim is open.

## Features
Claimant: submit a claim, list my claims, view claim detail + timeline,
answer an information request, see my notifications.
Officer: see the unassigned queue, pick up a claim, set a reserve amount,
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
- The real race (two officers at the same time) is covered by an EF Core concurrency token.
  Explain it in the README. Check it by hand in Swagger.

## We will not build
Real auth, file uploads, payments, microservices, MediatR/CQRS, repository layers,
currency conversion, WebSockets, anything in the cloud.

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
