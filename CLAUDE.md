# CLAUDE.md — Wallet

Digital wallet (personal portfolio project) with account-to-account transfers, merchant payments, virtual cards and real-time alerts. Every transaction goes through a fraud engine before it is settled.

The goal is to demonstrate professional architecture: event-driven microservices, Clean Architecture, financial consistency and observability, all running locally at zero cost.

---

## 1. Stack

| Layer | Technology |
|---|---|
| Backend | .NET 10 (C#), ASP.NET Core Minimal APIs |
| Local orchestration | Aspire (AppHost + ServiceDefaults + dashboard) |
| Database | Oracle Database Free (container), EF Core with the Oracle provider |
| Messaging | Kafka (container via Aspire), Confluent.Kafka client |
| Cache / counters | Redis (StackExchange.Redis) |
| Authentication | Keycloak (OIDC / JWT) |
| API Gateway | YARP |
| Real time | SignalR |
| Email (dev) | Mailpit |
| Frontend | Angular 22 (standalone, signals, Signal Forms) |
| Testing | xUnit, Testcontainers, NetArchTest, Vitest (Angular), k6 (load) |

Development environment: **Windows**, Docker Desktop with WSL2, cmd or PowerShell terminal. Example commands must work in both (avoid bash-only syntax).

---

## 2. Business logic

### 2.1 Concepts

- **Account:** a customer wallet, a merchant account or an internal system account (clearing, fees). Each account has a fixed currency (EUR by default).
- **Ledger:** the source of truth for money. Every movement is a set of **double-entry postings** (debits = credits). Postings are **immutable**: never `UPDATE` or `DELETE` them. Corrections are new reversal postings.
- **Balance:** derived from postings. A materialized projection may exist for fast reads, but it must always be rebuildable from the ledger.
- **Hold:** a temporary block on funds while a transaction is under review. Available balance = ledger balance − active holds.
- **Transfer:** a movement between two customer accounts.
- **Merchant payment:** same as a transfer, but the destination is a merchant account (may include a fee).
- **Virtual card:** linked to an account. A card authorization creates a merchant payment and follows the same saga.
- **Deposit (dev only):** money enters the system from the internal clearing account (debit clearing, credit customer), so the ledger always stays balanced.
- **Fraud decision:** `Approved`, `Review` or `Rejected`, with a score and reasons.

### 2.2 Transfer flow (saga orchestrated by Payments)

```
Pending → FundsReserved → FraudApproved → Settled
                       ↘ FraudReview  → (manual approval) → Settled
                       ↘ FraudRejected → Released (hold released)
Pending → Failed (e.g. insufficient funds when reserving)
```

1. `POST /transfers` with a mandatory `Idempotency-Key` header. Payments stores the `Transfer` as `Pending` and writes the event to the **outbox** in the same transaction.
2. Ledger consumes the request and creates a **hold**. If there are not enough available funds, it publishes a failure and the transfer becomes `Failed`.
3. Fraud consumes `transfers.requested`, evaluates the rules and publishes `fraud.decided`.
4. Payments reacts to the decision:
   - `Approved`: asks Ledger to **settle** (debit source, credit destination, hold consumed).
   - `Rejected`: asks Ledger to **release the hold** (compensation).
   - `Review`: the hold stays in place until an analyst decides in the back office.
5. Notifications consumes the final outcome and sends the alert (SignalR + email).

Settlement, reservations and hold releases have **no HTTP endpoints**. They only happen through Kafka events, so nobody can move money by calling an API directly.

### 2.3 Fraud engine

Hybrid architecture: scored rules now, an ML.NET model as an additional rule later.

| Rule | Signal | Points |
|---|---|---|
| HighAmount | Amount ≥ 1,000 | 40 |
| Velocity | ≥ 5 transfers in 10 min (includes rejected attempts) | 60 |
| DailyLimit | Total approved today > 5,000 | 80 |
| NewBeneficiary | First transfer to this destination and amount ≥ 500 | 30 |

Total score (max 100): **≥ 80 Rejected**, **≥ 50 Review**, otherwise **Approved**. A transfer between two accounts of the **same user** (e.g. alice's account A to alice's account B) is not scored: it is **Approved with score 0** (reason `OwnAccounts`) and does not count in the velocity, daily-limit or beneficiary counters, because the money stays with its owner. Thresholds and points are configurable in the `Fraud` section of `appsettings.json`. Counters live in Redis (sorted set for velocity, counter in cents for the daily limit, set of known beneficiaries). Decisions are stored per `TransferId` so a redelivered message returns the same decision.

### 2.4 Invariants that must never be violated

- Debits equal credits in every ledger movement.
- No customer account ever has a negative available balance.
- The same `Idempotency-Key` with the same payload always returns the same response. With a different payload it returns 422.
- A redelivered Kafka message never produces duplicate effects (inbox keyed by `EventId`).
- Monetary values always use `decimal` (C#) and `NUMBER(19,4)` (Oracle). Never `double` or `float`. In Redis they are stored in cents (`long`).
- Card data: store only a token, the last 4 digits and the expiry date. The full PAN and the CVV are never persisted or logged (they are simulated).

---

## 3. Architecture

### 3.1 Services

| Service | Responsibility | Persistence |
|---|---|---|
| Gateway | Single entry point, routing (YARP), JWT validation | — |
| Ledger | Accounts, double-entry postings, holds, balances | Oracle, schema `LEDGER` |
| Payments | Transfers and payments, saga orchestration, idempotency | Oracle, schema `PAYMENTS` |
| Cards | Virtual cards, authorizations, merchant simulator | Oracle, schema `CARDS` |
| Fraud | Risk evaluation, decisions, review queue | Redis + Oracle, schema `FRAUD` (audit) |
| Notifications | Real-time alerts and email | — |

Each service only accesses **its own** schema. Services communicate **only through Kafka events** (or HTTP via service discovery when a synchronous query is unavoidable). Never read another service's tables.

### 3.2 HTTP endpoints (exposed through the gateway as `/api/...`)

| Service | Endpoint groups |
|---|---|
| Ledger | Accounts (open, list mine, detail, balance), Statements (entries), Deposits (dev only) |
| Payments | Transfers (create with idempotency, status, history), MerchantPayments |
| Cards | Cards (issue, list, freeze/unfreeze, cancel, limits), MerchantSimulator (dev only) |
| Fraud | Reviews (pending queue, detail, approve, reject — `fraud-analyst` role), Decisions (audit), Evaluate (dev only) |
| Notifications | SignalR hub `/hubs/notifications`, Notifications (list, mark as read), Preferences |

Every service also exposes `/health` and `/alive` through ServiceDefaults. There are no login endpoints: authentication is handled entirely by Keycloak. Roles: `customer`, `merchant`, `fraud-analyst`.

> **Temporary, for testing only (until roadmap step 6, Keycloak + Gateway):** the current user is read from an `X-User-Id` HTTP header (e.g. `X-User-Id: alice`). It is **not authentication**: anyone can send any value. Code must get the user only through the `ICurrentUser` abstraction, never by reading the header directly, so that switching to the Keycloak JWT (`sub` claim) only replaces the `ICurrentUser` implementation. Remove the header implementation when Keycloak is added.

### 3.3 Repository structure (target)

```
Wallet.slnx
CLAUDE.md
db/startup/                       # idempotent SQL scripts run on every Oracle container start
src/
  Wallet.AppHost/                 # Aspire orchestration
  Wallet.ServiceDefaults/         # OpenTelemetry, health checks, resilience
  BuildingBlocks/
    Wallet.SharedKernel/          # Entity, AggregateRoot, ValueObject, Result, Error, Money, DomainEvent, handler interfaces
    Wallet.Messaging/             # Outbox, Inbox, base Kafka publisher/consumer, event envelope
    Wallet.Web/                   # IEndpoint, Result → ProblemDetails mapping, HTTP idempotency
  Wallet.Contracts/               # Integration events and topic names (shared)
  Wallet.Gateway/
  Services/
    Ledger/
      Wallet.Ledger.Domain/
      Wallet.Ledger.Application/
      Wallet.Ledger.Infrastructure/
      Wallet.Ledger.Api/
    Payments/  (same 4 layers)
    Cards/     (same 4 layers)
    Fraud/     (same 4 layers)
    Notifications/ (same 4 layers)
  Web/
    wallet-web/                   # Angular
tests/
  Wallet.ArchitectureTests/
  Wallet.<Service>.UnitTests/
  Wallet.<Service>.IntegrationTests/
  Wallet.IntegrationTests/        # cross-service flows (the transfer saga) with Testcontainers
```

### 3.4 Clean Architecture per service

Dependencies **always point inwards**: `Api → Infrastructure → Application → Domain`. The Domain depends on nothing except the SharedKernel.

- **Domain:** aggregates, value objects, domain events, business rules. No EF Core, no Kafka, no ASP.NET. Private constructors + factory methods that enforce invariants. Business methods return `Result`.
- **Application:** use cases (commands and queries with handlers), port interfaces (`IAccountRepository`, `IUnitOfWork`, `IEventPublisher`), input validation, DTOs. Orchestrates the use case; contains no business rules and no infrastructure details.
- **Infrastructure:** EF Core (DbContext, configurations, migrations), repositories, Kafka consumers/producers, Redis, external clients. Implements the Application interfaces. The unit of work turns domain events into outbox messages in the same transaction.
- **Api:** Minimal API endpoints, authentication, DI composition (`AddApplication()`, `AddInfrastructure()`). Thin endpoints: receive, call the handler, map the `Result`.

Example — a deposit: the **Api** endpoint builds the command; the **Application** handler loads the destination and clearing accounts and asks the domain to create the movement; the **Domain** (`LedgerTransaction.Deposit`) validates the accounts, creates the debit/credit postings, checks they balance and raises `FundsDeposited`; the **Infrastructure** saves postings and outbox message in one transaction.

Layering rules are enforced by architecture tests (NetArchTest) in `Wallet.ArchitectureTests`. A failing test there blocks the change.

### 3.5 Messaging

- **Transactional outbox:** the event is written in the same transaction as the state change. A worker publishes the outbox to Kafka.
- **Inbox:** every consumer records the processed `EventId` and ignores duplicates.
- **Common envelope** in `Wallet.Contracts`: all integration events inherit from a base record with `EventId` (Guid), `OccurredAt` and `CorrelationId`.
- **Message key = source account id**, to guarantee ordering per account.
- Serialization: `System.Text.Json` with `JsonSerializerDefaults.Web` and enums as strings. The options live in a single place (`Wallet.Messaging`).
- Manual offset commit only after processing and publishing. Invalid messages go to `<topic>.dlq`.

Topics:

| Topic | Producer | Consumers |
|---|---|---|
| `transfers.requested` | Payments | Ledger, Fraud |
| `ledger.account-opened` | Ledger | Fraud (account → owner list) |
| `ledger.funds-deposited` | Ledger | Notifications (step 5) |
| `ledger.funds-reserved` / `ledger.reservation-failed` | Ledger | Payments |
| `fraud.decided` | Fraud | Payments |
| `ledger.settle-requested` / `ledger.release-requested` | Payments | Ledger |
| `ledger.settled` / `ledger.released` | Ledger | Payments |
| `transfers.completed` / `transfers.failed` | Payments | Notifications |
| `cards.authorization-requested` | Cards | Payments |

Any new topic or event is added to this table and to `Wallet.Contracts`.

---

## 4. Code conventions — Backend

- C#: PascalCase for types, methods and properties; camelCase for variables and parameters; `_camelCase` for private fields. Descriptive names, no abbreviations.
- Nullable reference types enabled and warnings treated as errors (`Directory.Build.props`, which also sets `net10.0`, so `.csproj` files do not repeat it). Package versions centralized in `Directory.Packages.props`: `PackageReference` never has a `Version`. Transitive pinning is on; vulnerable transitive packages are pinned there with a comment naming the advisory.
- Tests use xUnit v3 on Microsoft.Testing.Platform (`global.json` → `test.runner`); test projects are `OutputType Exe` and need no `Microsoft.NET.Test.Sdk`.
- The AppHost registers .NET projects with `AddDotnetProject(name, path)` (the generic `AddProject<T>` is obsolete in Aspire 17).
- Comments only for non-obvious logic. No comments that restate the code.
- **Business errors** return `Result`/`Error` (never exceptions for normal flow). Exceptions are only for unexpected failures. The `Error → ProblemDetails` mapping lives in a single place (`Wallet.Web`).
- **Lightweight CQRS with our own interfaces** (`ICommandHandler<TCommand, TResult>`, `IQueryHandler<TQuery, TResult>`). Do not use MediatR.
- Endpoints organized by feature, one class per endpoint implementing `IEndpoint`, registered automatically by reflection. No `Program.cs` with dozens of `MapPost` calls.
- Read queries may use direct projections (EF Core `AsNoTracking` + `Select`) without going through the domain.
- Oracle: Oracle-compatible SQL (no MySQL/PostgreSQL-specific functions), always bind variables, table and column names in UPPER_SNAKE_CASE. Each DbContext sets `HasDefaultSchema("<SCHEMA>")`.
- Migrations are applied by a `Wallet.MigrationService` worker that the AppHost runs before the APIs (`WaitForCompletion`).
- Configuration through `IOptions<T>` validated at startup (`ValidateOnStart`). No secrets in `appsettings.json`: use user-secrets or Aspire parameters.
- Use `TimeProvider` instead of `DateTime.UtcNow` so code stays testable.

---

## 5. Code conventions — Frontend (Angular)

### 5.1 Core principle: zero duplication

- **Every visual component is reusable** and lives in `shared/ui`. Features compose these components; they never create their own buttons, inputs, tables, modals or badges.
- Before creating any component, pipe, directive or service, **search `shared/` to see if it already exists**. If something similar exists, extend it (new input, variant, content projection) instead of duplicating it.
- If a pattern appears in two places, extract it to `shared/` immediately.
- API types and HTTP clients are **generated from the gateway's OpenAPI**. Never write DTOs by hand.

### 5.2 Structure

```
src/app/
  core/                 # singletons: auth (Keycloak), interceptors, global error handler, SignalR, config
  shared/
    ui/                 # presentational components: button, input, select, money-input, money-display,
                        # data-table, card, modal, status-badge, page-header, empty-state, skeleton, toast
    layout/             # shell, sidebar, topbar
    pipes/              # money, masked-card, relative-time
    directives/
    utils/
  api/                  # generated from OpenAPI (do not edit by hand)
  features/
    accounts/
    transfers/
    payments/
    cards/
    notifications/
    fraud-review/       # back office for manual review
```

Each feature has lazy-loaded routes, one or more **container** components (fetch data and manage state) and feature-specific **presentational** components, which also only use `shared/ui`.

### 5.3 Rules

- Standalone components, `ChangeDetectionStrategy.OnPush`, state with **signals** (`signal`, `computed`, `linkedSignal`).
- Presentational components communicate only through `input()` / `output()` / `model()`. No data service injection.
- Forms with **Signal Forms**. Reusable validators in `shared/utils/validators`.
- HTTP reads with `httpResource` / `resource`; errors are handled in the global interceptor and shown via toast. Components do not repeat HTTP `try/catch`.
- Styling with design tokens (CSS custom properties, `--wl-*`) defined in a single theme file: `src/styles/_theme.scss`. No hardcoded colors or spacing in components.
- Monetary values are always displayed through `money-display` / the `money` pipe, never formatted by hand.
- File names and selectors in kebab-case; selector prefix `wl-`.
- Every `shared/ui` component has a unit test (Vitest).

---

## 6. Commands

Endpoints are called manually with **Postman** (no Swagger/Scalar UI and no `.http` files). Add `X-User-Id` to requests until Keycloak is in place.

```cmd
:: Start everything (containers + services + Angular + dashboard)
aspire run

:: Build and test (Docker Desktop must be running: Wallet.IntegrationTests starts its own containers)
dotnet build
dotnet test

:: Only the saga integration tests (about 1 minute; about 5 the first time, while their Oracle boots)
dotnet test --project tests\Wallet.IntegrationTests --artifacts-path ..\wallet-check

:: Same, while aspire run is up (the running APIs lock their bin folders): build everything outside the repo
dotnet build --artifacts-path ..\wallet-check
dotnet test --artifacts-path ..\wallet-check

:: Frontend on its own (Node >= 24.15; use npx so the project's Angular CLI is used, not a global one)
cd src\Web\wallet-web
npm install
npx ng serve
npx ng test --watch=false

:: Regenerate the API client after an API change (aspire run must be up for api:fetch)
npm run api:fetch
npm run api:generate

:: dotnet-ef is a local tool (dotnet-tools.json): run once after cloning
dotnet tool restore

:: New migration (Ledger example). The Infrastructure project is also the startup project: its
:: IDesignTimeDbContextFactory builds the DbContext, so the API (often locked by aspire run) is not involved.
dotnet ef migrations add <Name> --project src\Services\Ledger\Wallet.Ledger.Infrastructure --startup-project src\Services\Ledger\Wallet.Ledger.Infrastructure --output-dir Persistence\Migrations
```

The Oracle password (`Parameters:oracle-password`) is generated on the first run and stored by the Aspire CLI in `%USERPROFILE%\.aspire\secrets\<AppHost UserSecretsId>\Development.json` (not in `dotnet user-secrets`); it is also visible in the dashboard. Manual connection: `localhost:1521`, service `FREEPDB1`, user `system`.

---

## 7. Current status

Last updated: 2026-12-07. `main` on https://github.com/TiagoASM/Wallet (public) contains roadmap steps 1–2 and step 3 up to slice 7.2 plus the own-account rule, all checked live by the user. Slice 7.3 (completes step 3) is on `feat/payments-transfer-outcomes`, not merged yet. Tests on that branch: .NET 197 (4 of them Testcontainers integration tests) and Angular 79, all green.

### 7.1 Next session starts here

**Where we are.** Roadmap step 3 (Payments + Kafka + Fraud) is ✅ complete: a transfer goes through the whole saga, money really moves, and the outcome is announced for Notifications. Slices done in this order: (1) ✅ `Wallet.Contracts` + event envelope, (2) `Wallet.Messaging`: 2.1 ✅ JSON + serializer + Kafka producer, 2.2 ✅ outbox + publishing worker, 2.3 ✅ consumer + inbox + DLQ, (3) ✅ HTTP idempotency in `Wallet.Web` (deposits and transfers), (4) ✅ Payments domain + `POST /transfers` + `GET /transfers/{id}`, (5) ✅ Ledger reserves funds from `transfers.requested`, Payments reacts (FundsReserved / Failed), (6) ✅ Fraud service (rules engine, Redis counters, decision audit, `fraud.decided`), (7) saga completion: 7.1 ✅ Payments acts on the fraud verdict (either arrival order), 7.2 ✅ Ledger settles/releases and Payments reaches Settled/Released, extra ✅ transfers between a user's own accounts are approved without scoring (section 2.3), 7.3 ✅ (`transfers.completed` / `transfers.failed` + saga integration tests).

**Branches:** everything up to 7.2 is merged into `main` and pushed (2026-12-07). Current branch `feat/payments-transfer-outcomes` (slice 7.3, local only, from `main`; merge with `git merge --ff-only` after the user's OK).

**Checked live by the user (2026-12-07):** deposits and transfers through the outbox and Kafka; the full saga (Ledger, Fraud with Redis, Payments); the AccountOpened catch-up filling Fraud's owner list; own-account transfer (€10,000 between two of alice's accounts → Approved, score 0, `OwnAccounts` → `Settled`); the same to bob → Rejected → `Released`; idempotency (same key → `Idempotent-Replayed: true` and money once, same key + other body → 422, no key → 400).

**Next steps, in order:**
1. ✅ **Slice 7.3** (branch `feat/payments-transfer-outcomes`). Part 1: Payments publishes `TransferCompleted` on `transfers.completed` (Settled) and `TransferFailed` on `transfers.failed` (Failed, or Released with reason `Transfer.FraudRejected`; carries `Status`, `Reason`, `Description`), raised once by the `Transfer` aggregate on the final transition, key = source account id, nobody consumes them yet (Notifications, step 5). Part 2: `tests/Wallet.IntegrationTests` (see 7.3 Tests).
2. Roadmap step 4, Angular transfers feature. Needs first: a `GET /transfers` list endpoint (history; does not exist yet), the Payments OpenAPI snapshot `openapi/payments.json` + generated client, an `/api/payments` entry in `proxy.conf.mjs`, and `wallet-web` `WithReference(paymentsApi)` in the AppHost. Screen: send-transfer form (Signal Forms + money-input + one `Idempotency-Key` per opened form, like deposits), status that updates while the saga runs (poll `GET /transfers/{id}` until a final status), history list.

**Decisions taken in this session (do not re-ask):** `Confluent.Kafka`, `StackExchange.Redis` and creating the Fraud service are approved. `TransferRequested` carries `RequestedBy`. Account ownership is checked by Ledger (Payments only sees ids); a fake or foreign account ends the transfer as `Failed` with a reason (asynchronous, not an HTTP error). Velocity counts the current transfer (the 5th in 10 minutes fires); DailyLimit includes the current amount. Own-account transfers: Fraud keeps its own owner list from `ledger.account-opened` (not a sync HTTP call, not Fraud-after-hold) and those transfers skip the counters. `TRANSFERS.VERSION` concurrency token approved. Redis is only Fraud's fast, rebuildable counter store; money lives only in Ledger (Oracle).

**Known gaps (accepted for now):** idempotency keys never expire (no cleanup job); a transfer in `FraudReview` keeps its hold until the step 8 back office exists; Fraud has no HTTP endpoints yet; the `FraudDecided.Reasons` contract field is a string list (the only non-primitive contract field); `LedgerSeed.PublishMissingAccountOpenedAsync` is a temporary catch-up (section 7.5).

**Working style (the user is learning):** small steps; explain every new file in plain language before moving on; for anything Kafka or Redis give two explanations, "Professional" and "In plain words"; ask before starting the next chunk; before handing over, run the full build and tests (section 8 checklist) and show the numbers; never add AI attribution to commits; never write build output or large files to `C:`: build with `--artifacts-path ..\wallet-check` (on `D:`), which also works while `aspire run` locks the API `bin` folders. To check that an API boots after a change, build it to `D:\Projects\wallet-check\smoke-<name>` and start it with dummy connection strings; a "subscribed to ..." log line confirms the Kafka consumer wiring.

HTTP idempotency is a shared building block in `Wallet.Web` and is applied to **deposits too** (decided with the user: every endpoint that moves money must be safe to retry). The Angular forms create one `Idempotency-Key` when they open and reuse it on every submit, so retrying after a timeout or a double click never moves money twice. Once in place, a timeout only needs a plain "try again" message.
### 7.2 Infrastructure (`aspire run`)

- **Oracle Free** (`oracle`, host port 1521, persistent container, `wallet-oracle-data` volume) with database resource `wallet-db` → `FREEPDB1`. `db/` is copied in with `WithInitFiles`; `db/startup/01_schemas.sql` runs on **every** container start (the image ships a pre-built database, so creation-time setup scripts never run). It creates the schema-only accounts (`NO AUTHENTICATION`) `LEDGER`, `PAYMENTS`, `CARDS`, `FRAUD` with `CREATE USER IF NOT EXISTS` and, for local dev only, disables the failed-login limit so the Aspire health check cannot lock `SYSTEM` (ORA-28000) while the database boots. Every statement in that folder must be idempotent.
- **Kafka** (`kafka`, port 9092, `wallet-kafka-data`) with **Kafka UI** on http://localhost:8085, and **Redis** (`redis`, port 6379, TLS on with a self-signed dev certificate, `wallet-redis-data`, generated `redis-password`). `ledger-api` and `payments-api` have `WithReference(kafka)` + `WaitFor(kafka)` (outbox publishers); add the same to each service that produces or consumes. Topics are auto-created by the broker on first use. `fraud-api` has `WithReference(redis)` + `WaitFor(redis)` (connection string `redis`).
- **`migrations`** (`Wallet.MigrationService`): waits for `FREEPDB1` to open (retries every 5 s, up to 30 times, only on Oracle "still starting" errors ORA-01033/01109/12514/12528, because the Aspire health check passes before the PDB is open), applies pending Ledger migrations, runs `LedgerSeed` (creates the EUR clearing account if missing, then the AccountOpened catch-up), applies pending Payments and Fraud migrations, then exits. `ledger-api`, `payments-api` and `fraud-api` use `WaitForCompletion(migrations)`. When another service gets migrations, add its DbContext to this worker.
- **`wallet-web`**: Angular dev server on port 4200 (`Aspire.Hosting.JavaScript`), with `WithReference(ledgerApi)`.
- All infrastructure containers use a persistent lifetime. Docker Desktop's disk image lives on `D:` (the `C:` drive is nearly full: never put build output or other large files on `C:`, including the temp folder; use `..\wallet-check` on `D:`).

### 7.3 Backend

- Solution layout from section 3.3 for Ledger, Payments and Fraud (Domain / Application / Infrastructure / Api). Payments so far: `Transfer` aggregate (`Transfer.Request` → `Pending` + `TransferRequested`; payments only knows account ids, ownership and funds are checked by Ledger), `PaymentsDbContext` (`IUnitOfWork`, same outbox flow as Ledger through `Messaging/PaymentsOutboxMapper`: `TransferRequested` → `transfers.requested`, key = source account id, `CorrelationId` = transfer id), tables `TRANSFERS` (with `FAILURE_REASON`, `FAILURE_DESCRIPTION`), `OUTBOX_MESSAGES`, `IDEMPOTENCY_KEYS`, `INBOX_MESSAGES` (migrations `InitialPayments`, `AddTransferFailureAndInbox`). Payments consumes Ledger's answers (`AddEventConsumers()`, consumer group `payments`): `ledger.funds-reserved` → `Transfer.MarkFundsReserved` (Pending → FundsReserved), `ledger.reservation-failed` → `Transfer.Fail(reason, description)` (Pending → Failed). Both are idempotent (same answer again = success); any other transition returns `InvalidStatusTransition` and the Kafka handler throws, so the message is retried and then dead-lettered. `GET /transfers/{id}` returns `failureReason` / `failureDescription`. Payments also consumes `fraud.decided` (`FraudDecidedHandler` → `Transfer.RecordFraudDecision`). Ledger's hold and Fraud's verdict arrive in either order: the verdict is stored in `FRAUD_OUTCOME`/`FRAUD_SCORE` and acted on once the transfer is `FundsReserved`: Approved → `FraudApproved` + `SettlementRequested` (outbox → `ledger.settle-requested`), Rejected → `FraudRejected` + `ReleaseRequested` (→ `ledger.release-requested`), Review → `FraudReview` (hold kept). A verdict after a failed reservation is stored and changes nothing; the same verdict twice is success, a different one is `FraudAlreadyDecided`. `TRANSFERS.VERSION` is an optimistic concurrency token incremented by `PaymentsDbContext` on every change; a `DbUpdateConcurrencyException` bubbles up so the consumer retries (migration `AddTransferFraudDecisionAndVersion`). Contracts `Transfers/SettleRequested` and `Transfers/ReleaseRequested`. On its final transition the aggregate raises `TransferCompleted` (Settled) or `TransferFailed` (Failed / Released), mapped to the contracts of the same name on `transfers.completed` / `transfers.failed`. Payments consumes `ledger.settled` / `ledger.released` (`TransferCompletionHandlers` → `Application/Transfers/CompleteTransfer`): `FraudApproved` → `Settled`, `FraudRejected` → `Released` (final; repeating is success). Endpoints (need `X-User-Id`): `POST /transfers` (body `{ sourceAccountId, destinationAccountId, amount, currency? }`, required `Idempotency-Key`, answers **202 Accepted** with `{ id }` + `Location`, because the saga finishes later) and `GET /transfers/{id}` (status; 404 for other users' transfers), with the same `Program.cs` wiring as Ledger. Both services name their extension `AddInfrastructure`, so `Wallet.MigrationService` calls them through their classes.
- **`Wallet.SharedKernel`**: `Result`/`Result<T>`, `Error`/`ErrorType`, `Entity`, `AggregateRoot` (domain events), `IDomainEvent`, `ICommandHandler`, `IQueryHandler`, `Money` (decimal, max 4 decimal places, single-currency arithmetic), `Currency` (ISO 4217), `Identity/ICurrentUser`.
- **`Wallet.Web`**: `IEndpoint` + `AddEndpoints`/`MapEndpoints` (reflection), `AddHandlers(assembly)` (registers all handlers of an Application assembly, so Application has no DI code), `ApiResults.Problem` (Error → ProblemDetails: Validation 400, NotFound 404, Conflict 409, Failure 500, `code` extension), `AddApiJson()` (numbers must be JSON numbers so OpenAPI types decimals as `number`; enums as strings), **`Idempotency/`** (`IdempotencyMiddleware` via `app.UseIdempotency()` after `UseExceptionHandler`; endpoints opt in with `.RequireIdempotencyKey()` plus a `[FromHeader(Name = IdempotencyMiddleware.HeaderName)] string idempotencyKey` parameter so OpenAPI and the Angular client require the header; missing key → 400; same user + key + same method/path/body (SHA-256) → stored response replayed with `Idempotent-Replayed: true`, endpoint not run; different body → 422; first request still running → 409; responses 5xx and 409 are not stored (key released, safe to retry), every other response is; records in `IDEMPOTENCY_KEYS` (PK `USER_ID` + `IDEMPOTENCY_KEY`, the PK makes concurrent duplicates impossible) via `AddIdempotency<TDbContext>()` + `IdempotencyRecordConfiguration`, each store call in its own DbContext scope; no expiry/cleanup yet; a crash mid-request leaves the key "in progress" (409) forever, which is safe because the form gets a new key when reopened), and the TEMPORARY `AddHeaderCurrentUser()` / `RequireUser()` (X-User-Id → `ICurrentUser`, 401 when missing). Domain and Application must not reference it (architecture test).
- **Ledger domain**: `Account` aggregate (type, owner, currency, materialized `Balance`, holds, `AvailableBalance`; only `Clearing` may go negative) and `LedgerTransaction` aggregate (immutable balanced postings) with `Deposit` and `Settle`. Domain events `AccountOpened`, `FundsReserved`, `HoldReleased`, `FundsDeposited`, `TransferSettled` are raised on the aggregates. On save, `LedgerDbContext` passes them to `Messaging/LedgerOutboxMapper`, which turns the public ones into outbox rows in the same transaction (`FundsDeposited` → `ledger.funds-deposited`, `FundsReserved` → `ledger.funds-reserved`, `TransferSettled` → `ledger.settled`, `HoldReleased` → `ledger.released`, the hold reference being the transfer id; `AccountOpened` → `ledger.account-opened` only for user accounts, clearing/fees stay internal). `Wallet.MigrationService` also runs `LedgerSeed.PublishMissingAccountOpenedAsync` on every start: it writes the missing AccountOpened outbox rows for accounts opened before the event existed (compares with outbox rows of that type), so Fraud learns about them), then clears them after a successful save. Aggregates expose events through `IHasDomainEvents` (SharedKernel).
- **Ledger consumes `transfers.requested`** (`Infrastructure/Messaging/TransferRequestedHandler`, registered by `AddEventConsumers()` in the API, consumer group `ledger`): runs `Application/Transfers/ReserveFunds` (no HTTP endpoint). Checks: source exists and belongs to `RequestedBy` (otherwise "not found", so ids cannot be probed), destination exists and is a Customer or Merchant account, currencies match, enough available balance; then `Account.PlaceHold(transferId, ...)` and save. A hold already present for the transfer is success (redelivery). On a business failure the handler writes `ReservationFailed` (`Reason` = error code, `Description`) to the outbox; a `ConcurrencyConflict` throws so the consumer retries. Contracts `Ledger/FundsReserved` and `Ledger/ReservationFailed`. Ledger also consumes `ledger.settle-requested` (`SettleRequestedHandler` → `Application/Transfers/SettleTransfer`: `LedgerTransaction.Settle` writes debit source / credit destination for the **held** amount and consumes the hold, one save; a hold already Consumed is success) and `ledger.release-requested` (`ReleaseRequestedHandler` → `Application/Transfers/ReleaseHold`: `Account.ReleaseHold`, no posting; a hold already Released is success). Any failure there throws (retry, then DLQ), because Payments only asks after the hold exists. Contracts `Ledger/TransferSettled` and `Ledger/HoldReleased`.
- **Ledger persistence**: `ACCOUNTS`, `HOLDS`, `TRANSACTIONS`, `POSTINGS` (`Persistence/Configurations`), migrations `InitialLedger`, `AddLedgerTransactions`, `AddAccountBalanceCheck`, `AddOutboxMessages`, `AddIdempotencyKeys` and `AddInboxMessages` (Oracle `CHECK` `CK_ACCOUNTS_NON_NEGATIVE_BALANCE`: only `Clearing` may have a negative `BALANCE`, a second safety net behind the domain rule). Optimistic concurrency `VERSION` on accounts, also bumped when holds change. `LedgerDbContext` is the `IUnitOfWork` and turns `DbUpdateConcurrencyException` into `ConcurrencyConflictException`; handlers return `LedgerErrors.ConcurrencyConflict` (409, client may retry). Verified with 10 parallel deposits: 1 succeeds, 9 get 409, no lost update.
- **Ledger endpoints** (all need `X-User-Id`): `POST /accounts` (body `{ "currency": "EUR" }` optional, 201 with `{ id }` + `Location`), `GET /accounts` (current user's accounts), `GET /accounts/{id}` (404 for unknown ids and for other users' accounts), dev only `POST /accounts/{id}/deposits` `{ "amount": 250 }` with required `Idempotency-Key` header (mapped only in Development; own accounts only). Writes go through `IAccountRepository` / `ILedgerTransactionRepository`; reads through `IAccountQueries` (`AsNoTracking` + `Select`, held/available computed in SQL) returning `AccountDto`.
- **Fraud** (`fraud-api` in the AppHost with Oracle, Kafka and Redis; consumer group `fraud` reads `transfers.requested` next to Ledger, `Infrastructure/Messaging/TransferRequestedHandler` uses the event's `OccurredAt` as request time; publishes `fraud.decided` through its outbox via `FraudOutboxMapper`, key = source account id). Infrastructure: `Redis/RedisRiskCounters` (`StackExchange.Redis` 2.13.17, one `IConnectionMultiplexer` singleton, `AbortOnConnectFail = false`; keys `fraud:velocity:{user}` sorted set member = transfer id score = Unix ms, old entries trimmed, expiry 2× window; `fraud:approved:{user}:{currency}:{yyyyMMdd}` hash field = transfer id value = cents rounded **up**, expiry 2 days; `fraud:beneficiaries:{user}` set; multi-command writes use MULTI/EXEC), `FraudDbContext` (schema `FRAUD`, tables `FRAUD_DECISIONS` with PK `TRANSFER_ID` and `REASONS` as a JSON array because Oracle turns '' into NULL, `OUTBOX_MESSAGES`, `INBOX_MESSAGES`; migration `InitialFraud`, applied by `Wallet.MigrationService`), `AddFraudPolicy()` binds the `Fraud` appsettings section (all defaults written out in `Wallet.Fraud.Api/appsettings.json`) and refuses to start on invalid settings. Own-account transfers: Fraud keeps `FRAUD.ACCOUNT_OWNERS` (account id → owner, migration `AddAccountOwners`) from `ledger.account-opened` (`AccountOpenedHandler` → `Application/Accounts/RecordAccountOwner`, written once). `EvaluateTransfer` compares the destination owner with `RequestedBy`: equal → `RiskAssessment.OwnAccounts` (Approved, 0, `OwnAccounts`), no Redis read or write, also on redelivery (`FraudDecision.IsOwnAccountTransfer`). Only the destination is compared because Ledger refuses the hold when the source is not the requester's. An account Fraud has not heard of yet (event still on its way) is scored normally, which is the safe side. No HTTP endpoints yet (Reviews and dev Evaluate come with the back office). Domain `Decisions/`: `FraudPolicy` (points and thresholds of section 2.3 as defaults, `Problems()` for start-up validation; bound from the `Fraud` appsettings section in 6.2), `RiskSignals` (amount, transfers in the velocity window including this one and rejected ones, approved today without this one, new beneficiary), `RiskAssessment.Evaluate` (pure: Velocity counts this transfer, DailyLimit fires when approved today + this amount > limit, score capped at 100), `FraudDecision` aggregate (id = transfer id, so one decision per transfer; raises `FraudDecided`). Application: ports `IRiskCounters` (Redis; every write keyed by transfer id so redelivery never double counts), `IFraudDecisionRepository`, `IUnitOfWork`; `EvaluateTransfer` returns the stored decision when the transfer was already decided (and re-applies the idempotent approved-counter writes), otherwise records the attempt, reads the counters, scores, saves the decision, then records approved amount + beneficiary only for Approved. Counters are per user; daily total per user + currency + UTC day.
- **`Wallet.Contracts`** (no dependencies at all): `IntegrationEvent` base record (`EventId` = Guid v7 by default, `required OccurredAt` from `TimeProvider`, `required CorrelationId`), `Topics` (constants for every topic in 3.5 + `DeadLetter(topic)`), and `Transfers/TransferRequested` (includes `RequestedBy`, the user id, so Ledger can refuse a transfer from an account the user does not own). Events are sealed records with `required init` properties of primitive types only (Guid, decimal, string), so services never share domain types.
- **`Wallet.Messaging`** (references `Wallet.Contracts` and `Confluent.Kafka` 2.16.0; Infrastructure-level, Domain/Application must not use it): `MessagingJson.Options` (the single JSON configuration: Web defaults, enums as strings, read-only), `EventSerializer` (`Serialize`, `TypeName` = short record name, `Deserialize(typeName, json)` returns `null` for unknown types or invalid JSON so the consumer can dead-letter), `Kafka/IEventProducer` + `KafkaEventProducer` (singleton, `Acks.All` + `EnableIdempotence`, headers `event-type`/`event-id`/`correlation-id` from `EventHeaders`, flushes on dispose), `AddKafkaProducer()` (`KafkaOptions.BootstrapServers` from connection string `kafka`, validated on start). **Consumer** (`Consumers/`): handlers implement `IIntegrationEventHandler<TEvent>` and are registered with `AddEventHandler<TEvent, THandler>(topic)`; `AddKafkaConsumer<TDbContext>(groupId)` (one group per service, API only) runs `KafkaConsumer`: manual commit after handling, `AutoOffsetReset.Earliest`, one message at a time, a fresh DI scope per attempt; the **inbox** row (`Inbox/InboxMessage`, table `INBOX_MESSAGES`, PK `EVENT_ID` + `CONSUMER` = handler class name, `InboxMessageConfiguration` applied by the service DbContext) is added to the scope's DbContext before the handler runs, so it commits with the handler's changes and outbox rows; duplicates are skipped; a handler exception is retried 5 times (1 s, 2 s, ... backoff, partition order kept), then the original message goes to `<topic>.dlq` with header `dlq-reason`; unreadable messages (unknown `event-type` header or bad JSON) go to the DLQ at once. If the DLQ itself cannot be written the worker stops (host stops, offset not committed, message re-read on restart). Only the outbox worker calls the producer (`MessageTimeoutMs` 30 s). **Outbox**: `Outbox/OutboxMessage` (`Id` = `EventId`, type, topic, key, JSON payload, `ProcessedAt`, `Attempts`, `LastError`), `OutboxMessageConfiguration` (table `OUTBOX_MESSAGES` in the schema of the DbContext that applies it, `PAYLOAD` CLOB), `OutboxPublisher<TDbContext>` (BackgroundService: every 1 s takes up to 20 unprocessed rows oldest first, publishes, saves each one; on failure records the error and stops the batch to keep the order; at-least-once; single instance), `AddOutboxPublisher<TDbContext>()` (also registers the producer; API only, not the migration worker).
- **Tests**: `Wallet.ArchitectureTests` (layer rules + no cross-service references; add new services to `ServiceLayers.Services`; `ContractsTests`: Contracts depend on no Wallet project or framework, integration events are sealed), `Wallet.SharedKernel.UnitTests`, `Wallet.Ledger.UnitTests` (domain + handlers with fakes), `Wallet.Web.UnitTests`, `Wallet.Messaging.UnitTests` (event serialization), `Wallet.Payments.UnitTests` (domain + handlers with fakes), `Wallet.Fraud.UnitTests` (rules, decision, handlers with an in-memory fake of the Redis counters, `Fraud` settings binding), `Wallet.IntegrationTests` (the transfer saga end to end: `TransferSagaTests` covers Settled, Released after a fraud rejection, Failed for insufficient funds, and own accounts approved with score 0, checking balances and the `transfers.completed` / `transfers.failed` messages). How it runs: `WalletContainers` starts Oracle, Kafka and Redis with the generic `Testcontainers` package from the **same images as Aspire** (no Testcontainers modules, so nothing large is downloaded; Kafka uses Aspire's listener settings with a free host port chosen up front). Oracle uses `WithReuse(true)` (label `wallet.purpose=integration-tests`) and is never stopped by the tests, because a fresh one takes about 5 minutes to boot; readiness is checked by logging in and finding the LEDGER/PAYMENTS/FRAUD schemas (the log line is not reliable after a restart); delete that container in Docker Desktop to start clean. `WalletSystem` (class fixture) applies migrations and the clearing-account seed like `Wallet.MigrationService`, creates every topic from `Topics` up front (a consumer subscribed to a missing topic only notices it after minutes), then boots the real Ledger, Payments and Fraud `Program.cs` in memory with `WebApplicationFactory` (references use `Aliases`, because the three `Program` classes share a name) and `UseSetting` connection strings. `WalletUser` calls the APIs over HTTP like Postman, with a random user id per test so Redis counters never mix. Packages: `Testcontainers` 4.17.0, `Microsoft.AspNetCore.Mvc.Testing` 10.0.15.

### 7.4 Frontend (`src/Web/wallet-web`)

- Angular 22 (zoneless, standalone, OnPush declared explicitly although it is the default, Vitest, `wl` prefix). Run its tests from cmd/PowerShell: under Git Bash with `/d/...` paths Vitest fails to find its runner.
- `shared/layout`: `Shell` (grid: topbar, sidebar, routed content), `Sidebar` (input `items: NavItem[]`), `Topbar` (input `appName`, actions slot). Routes: `Shell` → lazy `features/accounts`.
- `shared/ui`: `button` (attribute `button[wlButton]`/`a[wlButton]`, `variant` primary|secondary|ghost, `disabled`, `loading` = spinner + blocked clicks without fading; use `[loading]` for buttons that start a request), `card` (optional `title`), `page-header` (`title`, `subtitle`, actions slot), `empty-state` (`title`, `message`, action slot), `money-display` (`amount`, `currency`, `size`; negatives in danger color), `text-input` (`label`, `[(value)]`, `committed` on Enter/blur, `inline`), `money-input` (Signal Forms `FormValueControl<number | null>`: `null` when empty, `NaN` when not a number, comma accepted; `label`, `currency`; shows the first error once touched), `toast` (`message`, `variant` info|success|danger, `dismissed`). `shared/utils/validators/money-validators`: `requiredAmount`, `validNumber`, `greaterThanZero`, `maxDecimals(n)` and `moneyAmount(path)` (all four, 4 decimals like the backend `Money`). `shared/utils/idempotency`: `newIdempotencyKey()` (`crypto.randomUUID()`) and `needsNewIdempotencyKey(status)` (true after a final answer; false for no status/timeout, 409 and 5xx, so the same key is reused to retry). `shared/pipes`: `money` (`Intl.NumberFormat`, 2 decimals, display only). Each has a Vitest spec.
- **API client**: `@hey-api/openapi-ts` (pinned dev dependency) generates `src/app/api/ledger/` from the committed snapshot `openapi/ledger.json` (`openapi-ts.config.ts`). `npm run api:fetch` (needs `aspire run`) saves the document without `servers`; `npm run api:generate` regenerates. Use the generated `*Resource` functions (`httpResource`) for reads and the SDK functions (`openAccount`, `deposit`, ...; they return a Promise of `{ data, error }`) for writes. Base URL `/api/ledger`; `proxy.conf.mjs` forwards it to the Ledger API address passed by Aspire (the Gateway replaces this in step 6).
- `core/auth` (TEMPORARY, remove with Keycloak): `DevUser` (signal in localStorage, default `alice`), `devUserInterceptor` (adds `X-User-Id` to `/api/` calls), `DevUserSwitcher` ("Acting as" box in the topbar).
- **Signal Forms** (Angular 22 API): `form(model, schema, { submission: { action } })`, `<form [formRoot]="f">` (submit marks fields touched and runs `action` only when valid), `[formField]="f.amount"` on native inputs or `FormValueControl` components.
- `core/toast`: `Toasts` service (`show`, `error`, `dismiss`, auto-close after 6 s) and `ToastOutlet` (placed once in `app.html`). `core/http/apiErrorInterceptor`: every failed `/api/` call becomes an error toast with the ProblemDetails `detail` (the backend error description), then the error is rethrown so callers know the call failed. It also cancels any `/api/` call after `apiTimeoutMs` (15 s) with a "took too long" toast: a service stopped in the Aspire dashboard never answers (Aspire's endpoint proxy keeps the connection open), so without the timeout requests stay pending forever. Components never display HTTP errors themselves.
- `features/accounts`: `AccountsPage` container (`getMyAccountsResource`, reloads when the dev user changes, "Open account" button, one deposit form open at a time; `openDeposit()` creates the form's idempotency key, every submit sends it, a final error rotates it; calls `deposit` and reloads) and presentational `AccountCard` (available large, balance and held, content slot for actions) and `DepositForm` (`currency`, `busy` in; `submitted(amount)`, `cancelled` out). Specs using `httpResource` render with `TestBed.tick()` and answer requests with `HttpTestingController` before `whenStable()` (which would otherwise wait for the pending request).
- `app.config.ts`: `provideHttpClient(withInterceptors([devUserInterceptor, apiErrorInterceptor]))` and `provideHeyApiClient(ledgerClient)`.

### 7.5 Temporary pieces to remove later

| Temporary | Replaced by |
|---|---|
| `X-User-Id` header, `HeaderCurrentUser`, `RequireUser()` | Keycloak JWT `sub` claim, `RequireAuthorization()` (step 6) |
| `DevUser`, `devUserInterceptor`, `DevUserSwitcher` (Angular) | Keycloak login |
| Angular dev proxy `proxy.conf.mjs` | YARP Gateway (step 6) |
| `LedgerSeed.PublishMissingAccountOpenedAsync` (catch-up for accounts opened before `ledger.account-opened` existed) | Can be removed once every environment has run it; harmless meanwhile |

### 7.6 Roadmap

Work in vertical slices: each backend feature is followed by its screen, so the API types are generated from the real OpenAPI and every slice works end to end.

1. ✅ Ledger backend: `Money`, accounts, double-entry postings, holds, dev deposits, EF mapping, migrations, `Wallet.MigrationService`, clearing account seed, account and deposit endpoints.
2. ✅ Angular: shell, first `shared/ui`, OpenAPI client generation, accounts list + open account, deposit form (Signal Forms, money-input, validators), toasts and the global error interceptor.
3. ✅ Payments backend: transfers with idempotency (shared HTTP idempotency in `Wallet.Web`, also applied to Ledger deposits and sent by the Angular deposit form), outbox/inbox (`Wallet.Messaging`, `Wallet.Contracts` with the event envelope) and the full saga, with a first Fraud service (rules engine, 4 layers).
4. Angular: transfers feature (send, status, history).
5. Notifications (SignalR + Mailpit) and live alerts in Angular.
6. Keycloak + Gateway, and login in Angular.
7. Cards + merchant simulator, with their screens.
8. Fraud review back office, observability, load tests (k6) and chaos testing.

Not created yet: `Wallet.Gateway`, Cards, Notifications, Fraud HTTP endpoints (Reviews, Decisions, dev Evaluate).

---

## 8. How to work in this repository

- Before changing code, read the relevant sections of this file and the existing code in the same layer to follow the pattern.
- After each change: `dotnet build` and `dotnet test` (and `ng test` when touching the frontend). Never mark a task as done with a failing build or failing tests.
- Before marking any task as done:
  1. Run `dotnet build` and confirm 0 errors (with `--artifacts-path ..\wallet-check` while `aspire run` is up, see section 6).
  2. Run `dotnet test` and confirm all tests pass.
  3. Show the actual results (number of tests passed/failed), don't just say "it passed".
  4. If anything fails, fix it and repeat. Don't hand over work with failures.
- New domain logic comes with unit tests; cross-service flows come with integration tests (Testcontainers).
- Ask for confirmation before: adding new NuGet/npm packages, creating a new service, changing already-published event contracts or changing the schema of an existing table.
- Never put secrets, connection strings or passwords in versioned files.
- When creating new projects, topics, events or conventions, update this file in the same change.
- Small commits, in English, using Conventional Commits (`feat(ledger): add hold creation`). Never add a `Co-Authored-By` trailer or any other AI attribution to commit messages or pull requests.
- One short-lived branch per piece of work that can be finished and merged in a day or two, named `<type>/<scope>-<topic>` with the Conventional Commit types (`feat/ledger-domain`, `feat/web-accounts`, `chore/solution-structure`). Never work directly on `main`; merge into `main` (fast-forward) only when build and tests are green.
