<div align="center">

# Cibdo

**A multi-currency digital wallet backend with a double-entry ledger at its core.**

[![CI](https://github.com/zeIbdo/Cibdo/actions/workflows/ci.yml/badge.svg)](https://github.com/zeIbdo/Cibdo/actions/workflows/ci.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![PostgreSQL 18](https://img.shields.io/badge/PostgreSQL-18-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Clean Architecture](https://img.shields.io/badge/architecture-clean-2ea44f)](#architecture)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Status](https://img.shields.io/badge/status-active%20development-orange)](#roadmap)

</div>

Cibdo lets users hold money in several currencies, send it to each other by username or email, and move it in and out through a payment provider. Every balance change is recorded as a balanced set of ledger entries, so the system can always show where each manat came from and where it went.

The design follows the way real payment companies build ledgers: Modern Treasury's ledger series, Square's Books, Stripe's Ledger, and Martin Fowler's accounting patterns. See [References](#references).

> **Status:** active development. Authentication, wallets, peer-to-peer transfers, transaction history, deposits and withdrawals work end to end, covered by unit tests and by integration tests against a real PostgreSQL, and checked by CI on every push. The payment provider is simulated: no real money moves. Admin and support tools come next. Track progress in the [Roadmap](#roadmap).

## Contents

- [Features](#features)
- [Architecture](#architecture)
- [Ledger design](#ledger-design)
- [Correctness and concurrency](#correctness-and-concurrency)
- [Payments and webhooks](#payments-and-webhooks)
- [Authentication](#authentication)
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
| Double-entry ledger: balanced transactions, debit/credit entries, debit-normal and credit-normal accounts | Done |
| `Money` value object with integer minor units and currency checks | Done |
| Wallets with one ledger account per currency (AZN, USD, EUR) | Done |
| Wallet lifecycle: active, frozen, closed | Done |
| Tiers with per-currency transfer caps and daily limits, enforced on every transfer | Done |
| Registration: user, wallet and AZN account created in one unit of work | Done |
| `POST /api/users/register` with RFC 9457 ProblemDetails errors | Done |
| Input validation pipeline (FluentValidation): every invalid field reported in one response | Done |
| Password policy: 8 to 128 characters with uppercase, lowercase, digit and symbol | Done |
| Concurrent duplicate registrations answered with 409, not 500 | Done |
| Password hashing with PBKDF2-HMAC-SHA512 at 210,000 iterations (OWASP) | Done |
| Login lockout: 15 minutes after 5 failed attempts | Done |
| JWT access tokens signed with RS256, public keys published as a JWKS, key rotation | Done |
| Refresh token rotation with reuse detection; only SHA-256 hashes stored | Done |
| Rate limiting on authentication endpoints, logout and logout everywhere | Done |
| `GET /api/users/me` and change password with every session revoked | Done |
| Breached-password check with Have I Been Pwned (k-anonymity) | Done |
| ProblemDetails for every error, including unhandled exceptions and empty 401/404 responses | Done |
| `GET /api/wallets/me`, `GET /api/currencies`, opening accounts in more currencies | Done |
| Peer-to-peer transfers with row locking, idempotency keys and a rolling 24-hour limit | Done |
| Transaction history with filters and keyset (cursor) pagination; transfer details; notes on transfers | Done |
| Deposits through a payment provider, credited when its signed webhook confirms them | Done |
| Withdrawals that hold the money at once and return it with a reversal if the payout fails | Done |
| Webhook endpoint with HMAC-SHA256 signatures, replay protection and deduplication (Standard Webhooks) | Done |
| Simulated payment provider that sends signed webhooks from a background service | Done |
| Rate limit of 30 money requests a minute per user, on top of the per-IP limits | Done |
| Admin and support tools: freeze wallets, reverse transfers, change tiers, audit log | Planned |
| Transactional outbox for reliable events | Planned |
| Two-factor authentication with authenticator apps | Post-v1 |
| Fees, weekly and monthly limits, currency exchange | Post-v1 |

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
- **Domain-Driven Design (tactical patterns).** Aggregates (User, Wallet, Account, LedgerTransaction with its entries, Tier with its limits, PaymentOrder, RefreshToken) protect their own rules: private setters, static `Create` factories that validate input, and methods like `Account.Apply` or `RefreshToken.Rotate` that refuse invalid state changes. `Money` is a value object. Aggregates reference each other by ID only, each aggregate root has its own repository, and expected failures are domain errors. Strategic DDD isn't applied, because the wallet is one bounded context.
- **Result pattern** for expected failures. Handlers return `Result<T>` with typed errors such as `Money.NegativeAmount` or `Account.InsufficientBalance`; each `ErrorType` maps to an HTTP status code at the API edge, and errors leave the API as RFC 9457 ProblemDetails with a machine-readable `code`. Exceptions mean bugs.
- **Validation pipeline.** FluentValidation validators run in a Mediator pipeline behavior before every handler. A failure comes back as a `Result` holding a `ValidationError`, not as an exception, and leaves the API as a 400 with the errors grouped by field. The behavior creates the typed failure through a static abstract interface member (`IFailureFactory<T>`), the same pattern as .NET's `IParsable<T>`, so no reflection is involved.
- **Repository per aggregate root** plus a unit of work for commands. The repository owns loading a whole aggregate and the row-locking SQL, so handlers read as business steps. Read queries (history, lists) bypass repositories and project straight from EF.
- **Own `User` entity** instead of `IdentityUser`, so the domain stays framework-free. Only Identity's password hasher is used, behind an `IPasswordHasher` interface.

### Domain model

```mermaid
erDiagram
    TIER ||--o{ TIER_LIMIT : "has"
    CURRENCY ||--o{ TIER_LIMIT : "limit in"
    TIER ||--o{ USER : "assigned to"
    USER ||--|| WALLET : "owns"
    USER ||--o{ REFRESH_TOKEN : "signs in with"
    WALLET ||--o{ ACCOUNT : "one per currency"
    CURRENCY ||--o{ ACCOUNT : "denominates"
    USER ||--o{ PAYMENT_ORDER : "requests"
    PAYMENT_ORDER |o--o| LEDGER_TRANSACTION : "settled by"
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

How `POST /api/transfers` runs:

```mermaid
sequenceDiagram
    participant C as Client
    participant H as Transfer handler
    participant DB as PostgreSQL

    C->>H: Transfer request + Idempotency-Key
    H->>DB: Key used before? Same request: return the stored result
    H->>H: Check recipient, wallet status, currency, per-transfer cap
    H->>DB: BEGIN
    H->>DB: INSERT recipient account ... ON CONFLICT DO NOTHING
    H->>DB: SELECT both accounts ORDER BY id FOR UPDATE
    H->>DB: Key used before? (a parallel retry may have just finished)
    H->>DB: Sum of transfers and withdrawals in the last 24 hours
    H->>H: Check daily limit and balance
    H->>DB: INSERT ledger transaction + 2 entries, UPDATE both balances
    H->>DB: COMMIT
    H-->>C: 201 Created
```

- **Pessimistic row locks**, always taken in ID order, so two opposite transfers between the same users can't deadlock.
- **Read Committed isolation.** The row locks provide the safety, which avoids the generic retry handling Serializable would need.
- **Idempotency keys** on every money-moving request, unique per user, so a retried request never moves money twice. Following the IETF Idempotency-Key draft: a missing key is a 400, a key reused with different data is a 422, and a retry gets the original 201 back with `Idempotent-Replayed: true`.
- **Limits inside the lock.** The daily limit is a rolling 24 hours shared by transfers and withdrawals, summed while the accounts are locked, so two parallel requests can't both slip under it.
- **Race-tested.** Integration tests fire 20 transfers at once at an account that can afford 10, send transfers in both directions at the same moment, and repeat one idempotency key 5 times in parallel: exactly 10 succeed, nothing deadlocks, and the money moves once. Withdrawals get the same treatment.
- **Database constraints as a backstop:** `CHECK (balance >= 0)`, `CHECK` constraints on every enum column, unique keys on usernames, emails and provider references, and at most one reversal per transaction.
- **Uniqueness races.** Registration checks usernames, emails and phone numbers up front for friendly errors, but the unique indexes are the real guarantee. When two requests race, Infrastructure translates Postgres error `23505` into an application-level exception (Application never references Npgsql), and the handler re-runs its checks to return the exact 409.

## Payments and webhooks

Money enters and leaves through a payment provider behind the `IPaymentProvider` interface. A provider answers later, not at once, so a request returns 202 Accepted with a payment order to poll at `GET /api/payments/{id}`, and the outcome arrives as a webhook.

```mermaid
sequenceDiagram
    participant C as Client
    participant A as Cibdo API
    participant P as Payment provider

    C->>A: POST /api/withdrawals + Idempotency-Key
    A->>A: One DB transaction: lock accounts, check limit and balance, hold the money, save the payment order
    A->>P: Request payout with our order id
    A-->>C: 202 Accepted, Location: /api/payments/{id}
    P->>A: Signed webhook: withdrawal.succeeded or withdrawal.failed
    A->>A: One DB transaction: record webhook id, lock order, complete or reverse the hold
    A-->>P: 200 OK
```

- **Payment orders are separate from the ledger.** An order tracks the conversation with the provider; the ledger records only balance changes. A deposit reaches the ledger when the provider confirms it.
- **Withdrawals hold the money first.** The amount leaves the balance as a pending ledger transaction before the provider is called, so it can't be spent while the payout is on its way. Success completes that transaction; failure posts a reversal with the opposite entries.
- **The provider is called after the commit**, so a slow provider never keeps account rows locked, and every payout has a record before it is requested.
- **Signed webhooks**, following the [Standard Webhooks](https://www.standardwebhooks.com/) spec: HMAC-SHA256 over the webhook id, timestamp and raw body, compared in constant time. Timestamps more than 5 minutes off are rejected, and several signatures are accepted so the secret can be rotated.
- **Each webhook takes effect once.** Its id is recorded in the same database transaction as the money movement (the inbox pattern), the payment order is locked while it is processed, and a finished order ignores later events.
- **Simulated provider.** It runs inside the API and sends real signed webhooks to the public endpoint after 3 seconds, with retries. Amounts ending in 13 (such as 50.13) fail, so both outcomes can be tried by hand.

Known gap: if the call to the provider fails, or its webhook never arrives, the order stays pending. A reconciliation job that asks the provider about old pending orders is planned.

## Authentication

The core flows are done. Email-based flows (forgot password, email verification, security emails) arrive once email sending exists, and two-factor authentication is planned after v1. The design:

- **Login** (`POST /api/auth/login`) by username or email. An unknown user, a wrong password and a locked account all get the same 401 with the same message, and the password is hashed in every case (against a dummy hash for unknown users), so neither the message, the status code nor the response time reveals which accounts exist (OWASP ASVS V6.3.8). A suspended account gets a 403, but only after the correct password. A successful login also revokes the session that browser already had, following OWASP's session fixation guidance.
- **Lockout.** Five failed attempts lock the account for 15 minutes, and a successful login resets the counter.
- **Access tokens** are JWTs valid for 15 minutes, signed with RS256. Only the API holds the private key. The public keys are published at `/.well-known/jwks.json`, and every token names its key in the `kid` header, so other services can verify tokens without the signing key. Tokens are explicitly typed (`typ: at+jwt`) and validation accepts nothing else. Rotation is one command: a new key is published immediately but only starts signing an hour later, after every cached copy of the key set has refreshed, so nobody gets logged out.
- **Refresh tokens** are random, valid for 7 days, and stored only as SHA-256 hashes. The browser receives them in a `Secure`, `HttpOnly`, `SameSite=Strict` cookie scoped to `/api/auth`, so JavaScript can never read them; the access token comes back in the response body and lives only in memory. Each use rotates the token: the old one is marked used and points to its successor. All tokens from one login share a family, and if a used token is ever presented again, it was stolen, so the whole family is revoked.
- **Refresh** (`POST /api/auth/refresh`) reads the cookie, rotates the token and returns a new access token. Two tabs refreshing together don't log the user out: overlapping requests are caught by optimistic concurrency (Postgres `xmin`), and a token reused within 30 seconds only gets a 401 so the tab retries with the new cookie. Reuse after that revokes the family. A suspended user is cut off at their next refresh.
- **Logout** revokes the session on the server and deletes the cookie; **logout everywhere** revokes every session of the user. An access token already issued keeps working until it expires, at most 15 minutes, the standard trade-off of stateless JWTs.
- **Current user** (`GET /api/users/me`) takes the user id from the token and reads the profile from the database, so a changed role or status shows at once.
- **Change password** (`POST /api/auth/change-password`) requires the current password, so a stolen access token can't take over the account, and wrong attempts count toward the lockout. On success every session on every device is revoked and the current device gets fresh tokens. Hashes made with an older iteration count are upgraded at the next login.
- **Breached passwords.** New passwords at registration and password change are checked against Have I Been Pwned's Pwned Passwords with k-anonymity: only the first 5 characters of the password's SHA-1 hash leave the server, and padded responses hide even which prefix was asked. If the service is unreachable, the check is skipped and logged, so registration never depends on a third party.
- **Rate limiting** per client IP with sliding windows: 10 requests a minute for login, register and change password, 30 for refresh and logout, 100 for everything else. Transfers, deposits and withdrawals also share a limit of 30 a minute per user, because a stolen token can be used from many IPs. The limiter runs after authentication, to know the user, and before authorization, so requests with forged tokens are counted too. Over the limit, the API returns 429 with `Retry-After`.

## Engineering practices

- .NET SDK pinned with `global.json`; `dotnet-ef` as a local tool
- Central Package Management (`Directory.Packages.props`) and shared build settings (`Directory.Build.props`)
- Nullable reference types, warnings as errors, `latest-recommended` analyzers, `.editorconfig` enforced at build time
- UUID v7 primary keys generated in .NET, snake_case naming, enums stored as strings, an index on every foreign key
- Timestamps set by an EF Core `SaveChanges` interceptor that uses `TimeProvider`, so tests can control the clock
- Secrets kept out of the repo with user-secrets and a gitignored `.env`
- GitHub Actions CI on every push and pull request: format check (`dotnet format --verify-no-changes`), Release build, tests
- Interactive API reference with [Scalar](https://github.com/scalar/scalar) in development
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

dotnet run tools/GenerateSigningKey.cs   # creates a JWT signing key and stores it in user-secrets

dotnet user-secrets set "PaymentProvider:WebhookSecret" \
  "whsec_$(openssl rand -base64 32)" \
  --project src/Cibdo.Api

dotnet tool restore
dotnet ef database update --project src/Cibdo.Infrastructure --startup-project src/Cibdo.Api
dotnet run --project src/Cibdo.Api --launch-profile https
```

Then open `https://localhost:7273/scalar` to browse and call the API.

### Test

```bash
dotnet test
```

Unit tests in `tests/Cibdo.UnitTests` cover the domain rules (money arithmetic, posting by normal balance, balanced transfers, wallet lifecycle, tier limits, user validation, login lockout, refresh token rotation, payment orders, withdrawal holds and reversals), webhook signatures, the validators and the validation pipeline behavior.

Integration tests in `tests/Cibdo.IntegrationTests` run the real API in memory (`WebApplicationFactory`) against PostgreSQL 18 started by Testcontainers, so Docker must be running. They call the API over HTTP like a client would and cover registration, login, lockout, refresh token rotation and reuse detection, logout, change password, forged JWTs, rate limiting, wallets, currencies, transfers, deposits, withdrawals and webhooks (forged, replayed, duplicated and out of order), including the race tests above. Time-based rules use `FakeTimeProvider`.

## Project structure

```
Cibdo/
├── .github/workflows/
│   └── ci.yml                  format check, build and tests on every push
├── docs/
│   ├── decisions.md            design decisions and the reasons behind them
│   └── schema.md               tables, constraints and ledger flows
├── src/
│   ├── Cibdo.Domain/           aggregates grouped by folder: Users, Wallets, Accounts, Ledger, Tiers, Currencies, Payments, RefreshTokens
│   ├── Cibdo.Application/      use cases (commands and queries) and their handlers
│   ├── Cibdo.Infrastructure/   DbContext, EF configurations, migrations, repositories, interceptors, payment provider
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
- [x] Register endpoint with validation pipeline and ProblemDetails errors
- [x] GitHub Actions CI: format check, build, tests
- [x] Authentication: login with lockout, RS256 JWT with JWKS and key rotation, refresh token rotation with reuse detection, rate limiting, logout, current user, change password, breached-password check
- [x] Endpoints for wallet and balances
- [x] Peer-to-peer transfers with locking and idempotency
- [x] Transaction history with filters and pagination
- [x] Deposits and withdrawals via simulated provider and signed webhooks
- [ ] Admin and support role, security audit log
- [ ] Reconciliation job for payment orders that stay pending
- [x] Integration tests with Testcontainers, running in CI
- [ ] Dockerfile for the API, health checks, image published to GitHub Container Registry
- [ ] Dependabot and CodeQL
- [ ] Observability: OpenTelemetry, Grafana, Prometheus, Seq
- [ ] Deployment with continuous delivery
- [ ] Transactional outbox, caching, SignalR notifications
- [ ] Notification service in Java (Spring Boot) consuming Kafka events: transfer and security emails, forgot password, email verification
- [ ] React + TypeScript frontend (Vite) in `web/`
- [ ] Post-v1: two-factor authentication, fees, weekly and monthly limits, currency exchange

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

Payments:

- [Standard Webhooks](https://www.standardwebhooks.com/)
- [The Idempotency-Key HTTP Header Field](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) (IETF draft)

Security and authentication:

- OWASP: [Application Security Verification Standard 5.0](https://owasp.org/www-project-application-security-verification-standard/), [Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html), [Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html), [Session Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html), [Forgot Password Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html)
- [RFC 9700: Best Current Practice for OAuth 2.0 Security](https://www.rfc-editor.org/rfc/rfc9700) (refresh token rotation and reuse detection)
- [RFC 8725: JSON Web Token Best Current Practices](https://www.rfc-editor.org/rfc/rfc8725) and [RFC 9068: JWT Profile for OAuth 2.0 Access Tokens](https://www.rfc-editor.org/rfc/rfc9068)
- [RFC 7517: JSON Web Key](https://www.rfc-editor.org/rfc/rfc7517) (the JWKS endpoint)
- [OAuth 2.0 for Browser-Based Applications](https://datatracker.ietf.org/doc/draft-ietf-oauth-browser-based-apps/) (IETF draft: token storage in the browser and the BFF pattern)
- [RFC 9457: Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457)
- [NIST SP 800-63B: Digital Identity Guidelines, Authentication](https://pages.nist.gov/800-63-4/sp800-63b.html)

## Contributing

Issues and pull requests are welcome. For anything bigger than a small fix, open an issue first so we can agree on the design.

Before you open a pull request:

1. Run `dotnet format`. CI rejects code that doesn't match `.editorconfig`.
2. Run `dotnet build`. Analyzer warnings fail the build.
3. Run `dotnet test`.
4. If you change a design decision, update [`docs/decisions.md`](docs/decisions.md).

## License

Cibdo is released under the [MIT License](LICENSE).
