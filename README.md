# ClaimsHub

A claims platform for motor and property insurance claims.
Claimants submit claims, track them and answer questions. Officers pick up, assess and
decide claims, and see workload and exposure reports.

One ASP.NET Core service (a modular monolith), PostgreSQL, Kafka for notifications,
and an Angular app.

## How to run

You need the .NET 10 SDK, Docker, and Node 22.22+, 24.15+ or 26+ for the frontend.

```bash
docker compose up -d                                         # PostgreSQL and Kafka
dotnet test                                                  # unit tests
dotnet run --project src/ClaimsHub.Api --launch-profile http # API on http://localhost:5150 (keeps running)
```

- Swagger UI: http://localhost:5150/swagger. Click **Authorize** and enter a user ID (see below).
- On first start the API makes the schema and adds seed data and 6 sample claims.

Frontend (in a second terminal, with the API running):

```bash
cd web
npm install
npm start          # http://localhost:4200
```

`npm install` may warn that it skipped the install script of `msgpackr-extract`. It is an
optional native speed-up used by the build tools; the app builds and runs without it.

The dev server sends `/api` to the API through a proxy, so the API does not need CORS.

Reset all data (needed after an entity change, see "Notes"):

```bash
docker compose down && docker compose up -d
```

## Seeded users

Login is fake: the client sends the `X-User-Id` header. The server loads the user and
role from the database and checks every role and ownership rule itself.

| ID | Name       | Role     | Policies                              |
|----|------------|----------|---------------------------------------|
| 1  | Claimant 1 | Claimant | MY-MOTOR-001, MY-PROPERTY-001, SG-MOTOR-001 |
| 2  | Claimant 2 | Claimant | SG-PROPERTY-001, TH-MOTOR-001, TH-PROPERTY-001 |
| 3  | Officer 1  | Officer  |                                       |
| 4  | Officer 2  | Officer  |                                       |

## API

| Method | Route | Who |
|---|---|---|
| POST | `/api/claims` | Claimant (own policy) |
| GET | `/api/claims/mine` | Claimant |
| GET | `/api/claims/{id}` | Claim owner or any officer |
| POST | `/api/claims/{id}/answer` | Claim owner |
| GET | `/api/policies/mine` | Claimant |
| GET | `/api/notifications/mine` | Claimant |
| GET | `/api/claims/queue` | Officer |
| GET | `/api/claims/assigned` | Officer |
| POST | `/api/claims/{id}/pickup` | Any officer, if the claim has no officer |
| PUT | `/api/claims/{id}/reserve` | Assigned officer |
| POST | `/api/claims/{id}/questions` | Assigned officer |
| POST | `/api/claims/{id}/settle` | Assigned officer |
| POST | `/api/claims/{id}/reject` | Assigned officer |
| GET | `/api/reports/workload` | Officer |
| GET | `/api/reports/exposure` | Officer |

Errors use ProblemDetails (RFC 9457):

| Code | When |
|---|---|
| 400 | Bad input (all field errors in one response) |
| 401 | No `X-User-Id`, or unknown user |
| 403 | Wrong role, or not the assigned officer |
| 404 | Not found, or a claimant opens another person's claim |
| 409 | Illegal status change, double pick-up, closed claim, or a concurrent update |
| 500 | Unexpected error, with a generic message. Details are only in the server log |

## Claim status

```
Submitted -> UnderReview <-> AwaitingInfo
UnderReview -> Settled | Rejected
```

- Open: Submitted, UnderReview, AwaitingInfo. Closed: Settled, Rejected. A closed claim never changes.
- From AwaitingInfo, the claimant must answer before the officer can settle or reject.
- Each status change writes one ClaimStatusHistory row (the timeline).

## Architecture

```mermaid
flowchart LR
    Web["Angular app<br/>web/ (port 4200)"] -->|"REST /api<br/>(dev-server proxy)"| Api

    subgraph Api["ClaimsHub.Api: one ASP.NET Core service (port 5150)"]
        Claims["Claims module<br/>endpoints, Claim rules,<br/>ClaimEventPublisher"]
        Policies["Policies module"]
        Reports["Reports module<br/>ReportCalculator"]
        Notifications["Notifications module<br/>endpoints, NotificationConsumer"]
    end

    Api -->|EF Core| Db[("PostgreSQL")]
    Claims -->|"ClaimStatusChangedEvent<br/>after the save"| Topic[["Kafka topic<br/>claim-status-changed"]]
    Topic -->|"consumer group<br/>notifications"| Notifications
```

Each module folder (`Claims/`, `Policies/`, `Reports/`, `Notifications/`) holds its
entities, `<Module>Dtos.cs` and `<Module>Endpoints.cs`. Modules talk through clear methods
or Kafka events. The Notifications module only knows the event, not the Claim entity.

## Frontend

One Angular app (`web/`) for both user types. The "Acting as" picker sets `X-User-Id` on every
request (an HTTP interceptor).

| Claimant | Officer |
|---|---|
| My claims, Submit a claim (choose a policy) | Queue (unassigned, oldest first), My claims (open, oldest first) |
| Claim page: status, next step, timeline, answer the open question | Claim page: pick up, reserve, ask a question, settle or reject (with a confirm step) |
| Notifications | Reports: workload (with a bar for open claims, one scale for all officers) and exposure |

- Plain CSS with theme tokens in `web/src/styles.css`. No UI library.
- On desktop (1024 px and wider) the officer's actions sit beside the claim details.
- Every screen that loads data has a loading and an error state. The claim, notification and
  exposure lists also have an empty state.
- Errors show the server's ProblemDetails message, with field errors under the matching field.
- UI audit and fixes: `docs/ui-audit.md`.

## Data model

```mermaid
erDiagram
    User ||--o{ Policy : "owns (claimant)"
    Policy ||--o{ Claim : has
    User |o--o{ Claim : "assigned officer"
    Claim ||--o{ ClaimStatusHistory : has
    User ||--o{ ClaimStatusHistory : "changed by"
    Claim ||--o{ InformationRequest : has
    User ||--o{ InformationRequest : "asked by (officer)"
    Claim ||--o{ Notification : about
    User ||--o{ Notification : "sent to (claimant)"
    ClaimStatusHistory ||--o| Notification : "source (unique)"

    User {
        int Id PK
        string Name
        string Role "Claimant | Officer"
    }
    Policy {
        int Id PK
        string PolicyNumber
        int ClaimantId FK
        string Market
        string Currency
        string Type "Motor | Property"
        decimal CoverageLimit "numeric(18,2)"
    }
    Claim {
        int Id PK
        int PolicyId FK
        string Description
        date IncidentDate
        string Status
        int AssignedOfficerId FK "nullable"
        decimal ReserveAmount "numeric(18,2)"
        decimal SettlementAmount "numeric(18,2), nullable"
        string RejectionReason "nullable"
        timestamptz SubmittedAt
        xid xmin "concurrency token"
    }
    ClaimStatusHistory {
        int Id PK
        int ClaimId FK
        string FromStatus "nullable"
        string ToStatus
        int ChangedByUserId FK
        timestamptz ChangedAt
    }
    InformationRequest {
        int Id PK
        int ClaimId FK
        string Question
        int AskedByOfficerId FK
        timestamptz AskedAt
        string Answer "nullable"
        timestamptz AnsweredAt "nullable"
    }
    Notification {
        int Id PK
        int UserId FK
        int ClaimId FK
        int StatusHistoryId FK "unique"
        string Message
        timestamptz CreatedAt
    }
```

Market, type, currency and coverage limit live on Policy only. A claim reads them through its policy.

## REST or Kafka, and why

| REST | Kafka |
|---|---|
| All reads and all claim actions | Notifications only |
| The user waits for the answer: "was my claim settled?" must be a yes or no now | A side effect: the settle must not fail or slow down because a notification failed |

- The API publishes one `ClaimStatusChangedEvent` per saved status change, only after `SaveChangesAsync` succeeds.
- The publish does not wait for Kafka. If Kafka is down, the claim action still returns 200 and the failure is logged.
- The event never holds the reserve.
- Only the Kafka consumer writes Notification rows. It commits the offset only after the row is saved.
- Kafka delivers "at least once", so an event can arrive twice. The unique `StatusHistoryId` keeps one notification per status change.
- New side effects (email, SMS) can read the same topic without a change to the claim code.

## Contract and async flow

- **The backend owns the contract.** The OpenAPI document is at `/openapi/v1.json` (Development).
  The TypeScript types in `web/src/app/api/models.ts` are written by hand to match the DTOs.
- **A claim is a long process, not one request.** The waiting is modelled as a status, not as
  an open connection: `AwaitingInfo` means "the claimant must answer". Each step is a short
  REST call that returns the updated claim.
- **The claimant learns about changes through notifications.** They are written by the Kafka
  consumer and read with REST. The claimant sees new ones when they reload; nothing is pushed.

## Prioritisation

Backend first, as the brief asks. Build order: setup, entities, status rules with tests,
claimant endpoints, officer endpoints, information requests, Kafka notifications, reports,
then the Angular app, then this README. Each step has its own commit, plus small follow-up
commits (see `git log`).

| Built | Left out, and why |
|---|---|
| All claim rules in one tested entity | Real login: out of scope for a sprint; the fake login still checks roles on the server |
| Role and ownership checks, 404 for other people's claims | File uploads: storage and scanning are a project of their own |
| Concurrency (`xmin`), exact money, UTC times | Payments, currency conversion |
| Kafka for notifications, idempotent consumer | Outbox and dead-letter topic: explained in Notes |
| Workload and exposure reports | A separate manager role: officers see the reports |
| A frontend for both roles | Live push of notifications, pagination |

## Decisions and trade-offs

| Decision | Why | Trade-off |
|---|---|---|
| One service, modules by folder | One database and one transaction per action; simple to run and explain | Modules scale together. They could be split later along module lines |
| Business rules in the `Claim` entity | One place for the rules; unit-tested without a database. Each method checks all rules before it changes anything | |
| Check order: access (401/403/404), then status (409), then input rules (400) | A user without access learns nothing about the claim | Shape checks (`AddValidation()`) run first. They reveal no data |
| 404, not 403, for another claimant's claim | 403 would tell an attacker that the claim exists (OWASP A01) | |
| Optimistic concurrency with `xmin` | Two officers acting at once: one wins, the other gets 409. No locks held | The loser must reload and try again |
| `decimal` and `numeric(18,2)`, input with more than 2 decimals is 400 | Money is exact. Postgres never rounds silently | |
| Enums stored as text | A stored number would point to the wrong value if the enum order changed | Slightly larger columns |
| Reserve hidden from claimants | It is the insurer's internal estimate | |
| Exposure grouped by market, type and currency | Amounts in different currencies are never added | No total across currencies (no conversion) |
| Reports grouped in C# (`ReportCalculator`) | The grouping is unit-tested without a database | All rows load into memory. With many claims, group in SQL |
| Sample claims made through the `Claim` methods | They have a real status history | They are not sent to Kafka, so they make no notifications |

## Notes

- The brief does not name the six markets. We seed 3 example markets: MY/MYR, SG/SGD, TH/THB.
- The coverage limits in the seed are example values.
- Our 3 currencies use 2 decimal places. Other currencies may differ.
- We use `EnsureCreated()` for this sprint. It does not update an existing schema, so after an
  entity change run `docker compose down` and `docker compose up -d`. A real project would use
  EF migrations to version schema changes.
- **Concurrency token (`xmin`).** Postgres changes a row's `xmin` value on every update.
  EF Core adds `WHERE "Id" = @id AND xmin = @old` to each update. If another request saved
  the claim first, no row matches, EF Core throws, and the API returns 409.
  To check it by hand:
  - In Swagger, pick up a queued claim as user 3, then as user 4. The second call gets 409
    from the domain rule ("already assigned").
  - To hit the real race, send both at the same moment. One gets 200, the other gets 409.
    The 409 comes from either `xmin` or the domain rule, depending on timing:
    ```bash
    curl -X POST -H 'X-User-Id: 3' http://localhost:5150/api/claims/1/pickup &
    curl -X POST -H 'X-User-Id: 4' http://localhost:5150/api/claims/1/pickup &
    wait
    ```
- Saving to the database and publishing to Kafka is not atomic. If the app crashes between
  them, the event is lost. The fix is the outbox pattern (not built).
- If the consumer cannot handle an event, it retries it every 5 s and later events wait.
  A dead-letter topic (a place to park failed events) is not built.
- The frontend hides buttons by role only for usability. The server still enforces every
  role and ownership rule.
- The frontend never calculates money. It only displays amounts from the server.
  `IncidentDate` is a date only and is shown exactly as stored (for example `2026-11-29`).
  Timestamps are stored in UTC and shown in the browser's local time.

## Known limitations

- Fake login: anyone can send any `X-User-Id`.
- Events are lost if the app crashes between the save and the publish, or if Kafka stays down
  longer than the 10-second send timeout.
- A notification appears only when the claimant reloads. Nothing is pushed live.
- Reserve changes do not write a history row, so there is no audit trail for them.
- No pagination on lists.
- Tests cover the domain rules and the report grouping only. No database, Kafka or frontend tests.
- The frontend reads money as a JavaScript number. It shows amounts up to 15 significant digits
  exactly. The server allows larger amounts.
- The frontend types are written by hand, so an API change can break them without a build error.
- The "Acting as" list in the frontend repeats the seeded users. There is no users endpoint.

## What I would do next

1. Real login (OpenID Connect), with the role taken from the token.
2. The outbox pattern and a dead-letter topic.
3. EF Core migrations instead of `EnsureCreated()`.
4. Integration tests with real PostgreSQL and Kafka in containers (Testcontainers).
5. An audit history for reserve changes.
6. Pagination and filters on the claim lists.
7. Money sent as strings in JSON, so the frontend never loses digits.
8. Generate the frontend types from the OpenAPI document.
9. Frontend tests for the claim page actions.

## AI usage

See `AI_JOURNAL.md`: each step, what I asked, what the AI gave, and what I accepted or changed.
