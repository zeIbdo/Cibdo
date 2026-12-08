<div align="center">

# Cibdo

**A multi-currency digital wallet backend with a double-entry ledger at its core.**

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![PostgreSQL 18](https://img.shields.io/badge/PostgreSQL-18-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Clean Architecture](https://img.shields.io/badge/architecture-clean-2ea44f)](#architecture)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Status](https://img.shields.io/badge/status-active%20development-orange)](#roadmap)

</div>

Cibdo lets users hold money in several currencies, send it to each other by username or email, and move it in and out through a payment provider. Every balance change is recorded as a balanced set of ledger entries, so the system can always show where each manat came from and where it went.

The design follows the way real payment companies build ledgers: Modern Treasury's ledger series, Square's Books, Stripe's Ledger, and Martin Fowler's accounting patterns. See [References](#references).

> **Status:** active development. The domain model, ledger rules, persistence layer and user registration are in place and covered by unit tests. Authentication, the HTTP API and transfers come next. Track progress in the [Roadmap](#roadmap).

## Contents

- [Features](#features)
- [Architecture](#architecture)
- [Ledger design](#ledger-design)
- [Correctness and concurrency](#correctness-and-concurrency)
- [Engineering practices](#engineering-practices)
- [Getting started](#getting-started)
- [Project structure](#project-structure)
- [Roadmap](#roadmap)
- [References](#references)
- [Contributing](#contributing)
- [License](#license)

## Features

| Feature | Status |
|---|---|
| Double-entry ledger: balanced transactions, debit/credit entries, debit-normal and credit-normal accounts | ✅ Done |
| `Money` value object with integer minor units and currency checks | ✅ Done |
| Wallets with one ledger account per currency (AZN, USD, EUR) | ✅ Done |
| Wallet lifecycle: active, frozen, closed | ✅ Done |
| Tiers with per-currency transfer caps and daily limits | ✅ Done (model) |
| Registration: user, wallet and AZN account created in one unit of work | ✅ Done |
| Password hashing with PBKDF2-HMAC-SHA512 at 210,000 iterations (OWASP) | ✅ Done |
| JWT access tokens with refresh token rotation and reuse detection | 🚧 Next |
| Peer-to-peer transfers with row locking and idempotency keys | 📋 Planned |
| Deposits and withdrawals through a simulated provider, confirmed by signed webhooks | 📋 Planned |
| Transaction history with filters and pagination | 📋 Planned |
| Admin and support tools: freeze wallets, reverse transfers, change tiers, audit log | 📋 Planned |
| Transactional outbox for reliable events | 📋 Planned |
| Fees, weekly and monthly limits, currency exchange | 📋 Post-v1 |

## Architecture

Clean Architecture with four projects. Dependencies point inward, and the Domain project has no framework references.

```mermaid
flowchart LR
    Api["Cibdo.Api<br/>Minimal APIs, composition root"]
    Infra["Cibdo.Infrastructure<br/>EF Core, PostgreSQL, repositories, hashing"]
    App["Cibdo.Application<br/>Commands, queries, handlers"]
    Domain["Cibdo.Domain<br/>Aggregates, value objects, rules"]

    Api --> App
    Api --> Infra
    Infra --> App
    App --> Domain
    Infra --> Domain
```

- **CQRS** with the source-generated [Mediator](https://github.com/martinothamar/Mediator) library. Handlers are discovered at compile time, so a missing handler shows up as a build warning, and with warnings as errors the build fails.
- **Rich domain model.** Entities expose private setters and static `Create` factories that validate input. Aggregates reference each other by ID only.
- **Result pattern** for expected failures. Handlers return `Result<T>` with typed errors such as `Money.NegativeAmount` or `Account.InsufficientBalance`; each `ErrorType` maps to an HTTP status code at the API edge. Exceptions mean bugs.
- **Repository per aggregate root** plus a unit of work for commands. The repository owns loading a whole aggregate and the row-locking SQL, so handlers read as business steps. Read queries (history, lists) bypass repositories and project straight from EF.
- **Own `User` entity** instead of `IdentityUser`, so the domain stays framework-free. Only Identity's password hasher is used, behind an `IPasswordHasher` interface.

### Domain model

```mermaid
erDiagram
    TIER ||--o{ TIER_LIMIT : "has"
    CURRENCY ||--o{ TIER_LIMIT : "limit in"
    TIER ||--o{ USER : "assigned to"
    USER ||--|| WALLET : "owns"
    WALLET ||--o{ ACCOUNT : "one per currency"
    CURRENCY ||--o{ ACCOUNT : "denominates"
    LEDGER_TRANSACTION ||--|{ ENTRY : "contains"
    ACCOUNT ||--o{ ENTRY : "posted to"
```

Wallets and accounts are separate aggregates. A wallet is the product the user sees (freeze and close happen there). An account is a ledger concept, and system accounts such as `cash-AZN` belong to no wallet. Because a transfer touches exactly two accounts, it locks exactly two rows, and a USD transfer never blocks an AZN transfer from the same user.

## Ledger design

- **Double-entry.** In every ledger transaction, total debits equal total credits. The domain creates entries in matching debit/credit pairs from a single `Money` amount, so a transfer can't come out unbalanced.
- **Direction plus normal balance.** Entries store a direction instead of a signed amount. A user's wallet account is credit-normal (the platform owes the user that money); the cash account is debit-normal (an asset). An entry in the same direction as the account's normal balance increases it, the opposite direction decreases it.
- **Integer money.** Amounts are `bigint` minor units in the database and `long` in the domain: 1.50 AZN is stored as 150. The `Money` value object keeps amount and currency together, and an account rejects money in the wrong currency.
- **Immutable history.** Entries are never updated or deleted, and ledger foreign keys use `ON DELETE RESTRICT`. A mistake gets corrected with a reversal transaction, so the audit trail stays complete.
- **Cached balances.** Each account stores its balance, updated in the same database transaction as its entries. The entries stay the source of truth.

| Flow | Debit | Credit |
|---|---|---|
| Deposit 50 AZN (on webhook confirmation) | `cash-AZN` 50 | user wallet 50 |
| Withdraw 30 AZN (pending until webhook) | user wallet 30 | `cash-AZN` 30 |
| Transfer 20 AZN, A to B | A's wallet 20 | B's wallet 20 |
| Failed withdrawal | reversal transaction with opposite entries | |
| Transfer 100 with a 5 fee (post-v1) | sender 105 | receiver 100, `fees-AZN` 5 |

## Correctness and concurrency

Designed for the transfer flow, which is the next milestone:

```mermaid
sequenceDiagram
    participant C as Client
    participant H as Transfer handler
    participant DB as PostgreSQL

    C->>H: Transfer request + Idempotency-Key
    H->>DB: BEGIN
    H->>DB: Look up idempotency key (return stored result on retry)
    H->>DB: SELECT ... FOR UPDATE on lower account ID
    H->>DB: SELECT ... FOR UPDATE on higher account ID
    H->>H: Check wallet status, tier limits, balance
    H->>DB: INSERT ledger transaction + 2 entries
    H->>DB: UPDATE both cached balances
    H->>DB: COMMIT
    H-->>C: Result
```

- **Pessimistic row locks**, always taken in ID order, so two opposite transfers between the same users can't deadlock.
- **Read Committed isolation.** The row locks provide the safety, which avoids the generic retry handling Serializable would need.
- **Idempotency keys** on every money-moving request, unique per user, so a retried request never moves money twice.
- **Database constraints as a backstop:** `CHECK (balance >= 0)`, `CHECK` constraints on every enum column, unique keys on usernames, emails and provider references.

## Engineering practices

- .NET SDK pinned with `global.json`; `dotnet-ef` as a local tool
- Central Package Management (`Directory.Packages.props`) and shared build settings (`Directory.Build.props`)
- Nullable reference types, warnings as errors, `latest-recommended` analyzers, `.editorconfig` enforced at build time
- UUID v7 primary keys generated in .NET, snake_case naming, enums stored as strings, an index on every foreign key
- Timestamps set by an EF Core `SaveChanges` interceptor that uses `TimeProvider`, so tests can control the clock
- Secrets kept out of the repo with user-secrets and a gitignored `.env`
- Every design decision written down with its reason in [`docs/decisions.md`](docs/decisions.md)

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/)

### Run

```bash
git clone https://github.com/zeIbdo/Cibdo.git
cd Cibdo

cp .env.example .env    # set POSTGRES_USER, POSTGRES_PASSWORD, POSTGRES_DB
docker compose up -d

dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5432;Database=<db>;Username=<user>;Password=<password>" \
  --project src/Cibdo.Api

dotnet tool restore
dotnet ef database update --project src/Cibdo.Infrastructure --startup-project src/Cibdo.Api
dotnet run --project src/Cibdo.Api
```

### Test

```bash
dotnet test
```

Unit tests in `tests/Cibdo.UnitTests` cover the domain rules: money arithmetic, posting by normal balance, balanced transfers, wallet lifecycle, tier limits and user validation.

## Project structure

```
Cibdo/
├── docs/
│   ├── decisions.md            design decisions and the reasons behind them
│   └── schema.md               tables, constraints and ledger flows
├── src/
│   ├── Cibdo.Domain/           aggregates grouped by folder: Users, Wallets, Accounts, Ledger, Tiers, Currencies
│   ├── Cibdo.Application/      use cases (commands and queries) and their handlers
│   ├── Cibdo.Infrastructure/   DbContext, EF configurations, migrations, repositories, interceptors
│   └── Cibdo.Api/              Minimal API host
├── tests/
│   ├── Cibdo.UnitTests/
│   └── Cibdo.IntegrationTests/
├── compose.yaml
├── Directory.Build.props
├── Directory.Packages.props
└── global.json
```

## Roadmap

- [x] Solution setup, Central Package Management, analyzers, Docker Compose for Postgres
- [x] Domain model: Currency, Tier, User, Wallet, Account, LedgerTransaction, Money
- [x] EF Core mappings, seed data, initial migration
- [x] User registration
- [ ] Authentication: JWT with refresh token rotation
- [ ] Endpoints for register, login, wallet and balances
- [ ] Peer-to-peer transfers with locking and idempotency
- [ ] Transaction history with filters and pagination
- [ ] Deposits and withdrawals via simulated provider and signed webhooks
- [ ] Admin and support role, audit log
- [ ] Integration tests with Testcontainers
- [ ] GitHub Actions CI, Dockerfile for the API
- [ ] Transactional outbox, caching, SignalR notifications
- [ ] Vanilla JS frontend
- [ ] Post-v1: fees, weekly and monthly limits, currency exchange

## References

Material that shaped the design:

- Modern Treasury: [Accounting for Developers, Part I](https://www.moderntreasury.com/journal/accounting-for-developers-part-i) and [Part II: a wallet app](https://www.moderntreasury.com/journal/accounting-for-developers-part-ii)
- Modern Treasury: [How to Scale a Ledger](https://www.moderntreasury.com/journal/how-to-scale-a-ledger-part-i) (Parts I to VI)
- Square: [Books, an immutable double-entry accounting database service](https://developer.squareup.com/blog/books-an-immutable-double-entry-accounting-database-service/)
- Stripe: [Ledger, Stripe's system for tracking and validating money movement](https://stripe.dev/blog/ledger-stripe-system-for-tracking-and-validating-money-movement)
- Martin Fowler: [Accounting patterns](https://martinfowler.com/apsupp/accounting.pdf)
- Martin Kleppmann: [Accounting for computer scientists](https://martin.kleppmann.com/2011/03/07/accounting-for-computer-scientists.html)
- Open-source ledgers: [Blnk](https://github.com/blnkfinance/blnk), [Formance Ledger](https://github.com/formancehq/ledger)
- PostgreSQL docs: [numeric types](https://www.postgresql.org/docs/current/datatype-numeric.html), [constraints](https://www.postgresql.org/docs/current/ddl-constraints.html), [transaction isolation](https://www.postgresql.org/docs/current/transaction-iso.html), [explicit locking](https://www.postgresql.org/docs/current/explicit-locking.html)

## Contributing

Issues and pull requests are welcome. For anything bigger than a small fix, open an issue first so we can agree on the design.

Before you open a pull request:

1. Run `dotnet build`. Analyzer warnings fail the build.
2. Run `dotnet test`.
3. If you change a design decision, update [`docs/decisions.md`](docs/decisions.md).

## License

Cibdo is released under the [MIT License](LICENSE).
