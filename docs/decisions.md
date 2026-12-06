# Cibdo — Design Decisions

One line per decision and why. Add new ones at the bottom of their section.

## Scope (v1)

- One wallet per user, many currencies (AZN, USD, EUR); transfers only within the same currency — exchange needs rates and a 4-account model, deferred.
- Admin role exists (view, freeze/unfreeze, reverse, change tier) — built after core transfers.
- Deposits and withdrawals go through a simulated payment provider behind an interface, confirmed by signed webhooks — realistic flow without banking licenses.
- Fees and weekly/monthly limits are post-v1; v1 has per-transfer cap and daily limit per tier and currency.
- No self-transfers. Recipient found by username or email. Recipient sees a partial sender name.

## Ledger

- Double-entry ledger with debit/credit direction and debit-normal/credit-normal accounts — standard accounting model, matches Modern Treasury / Square designs.
- Entries are immutable; mistakes are fixed with reversal transactions — keeps a full audit trail.
- Account balance is a cached column updated atomically with entries; entries are the source of truth.
- Money is `bigint` minor units everywhere (DB and domain) — integers are exact; decimal places only matter at input/output.
- Domain operations take the `Money` value object (`Account.Apply`, `LedgerTransaction.CreateTransfer`), so an amount never travels without its currency and the currency is checked against the account; entities store `long` + currency code.
- `ledger_transactions.amount` is the requested business amount, not the sum of entries — stays correct once fees add extra entries.
- Named `LedgerTransaction`, not `Transaction` — avoids confusion with DB transactions and `System.Transactions`.

## Concurrency

- Pessimistic row locking (`SELECT ... FOR UPDATE`) on both accounts, lower ID first — simple to reason about, no retry logic, ordering prevents deadlocks.
- Postgres default isolation (Read Committed) — row locks give the safety; Serializable rejected because it needs generic retry handling.
- CHECK balance ≥ 0 in the database as a last line of defense.
- Idempotency key on every money-moving request, unique per user — retries can't move money twice.

## Database

- PostgreSQL (not MSSQL) — also useful for the planned move to Java.
- UUID v7 IDs generated in .NET; snake_case names; enums stored as strings.
- `ON DELETE RESTRICT` on ledger relationships — money history is never deleted by a side effect.
- Wallets separated from accounts — a wallet is the user-facing product (freeze/close in one place), accounts are ledger concepts.

## Architecture

- Clean Architecture: Domain ← Application ← Infrastructure / Api.
- CQRS with the source-generated `Mediator` library (martinothamar, MIT) instead of MediatR: no license key (MediatR 13+ is commercial with a free tier that needs a key), and handlers are discovered at build time, so a missing handler is a compile-time warning instead of a runtime error. Registered as Scoped because handlers use the scoped DbContext.
- Repositories per aggregate root for commands (e.g. `IWalletRepository.GetByUserIdAsync`, `IAccountRepository.GetForUpdateAsync`), with `IUnitOfWork.SaveChangesAsync` to commit; no generic `IRepository<T>`. Reasons: the row-locking SQL lives in one place instead of every money handler, a repository always loads a whole aggregate (no forgotten `Include`), and handlers read as business steps without EF types. Reads (history, lists) skip repositories and query directly. Interfaces live in Domain next to their aggregate, implementations in Infrastructure.
- Light DDD: rich entities, value objects (Money), aggregates (Currency, Tier+TierLimits, User, Wallet, Account, LedgerTransaction+Entries), domain errors. No strategic DDD — one bounded context.
- Wallet and Account are separate aggregates, not one. System accounts (e.g. `cash-AZN`) belong to no wallet, and a transfer changes only two accounts: as its own aggregate, Account lets a transfer load and lock exactly the two rows it changes. As one Wallet+Accounts aggregate, every transfer would load all currency accounts of the wallet, and a USD transfer would block an unrelated AZN transfer of the same user. Rules that need both (a frozen wallet can't send, close only at zero balances) are checked in the handler, which loads both.
- Domain folders grouped by aggregate (Users/, Wallets/, Ledger/...), shared building blocks in Common/.
- Result pattern for expected failures; exceptions only for programming bugs.
- Error codes use `Area.Name` format (e.g. `Money.NegativeAmount`); `ErrorType` maps to HTTP status in the API layer.
- Timestamps set by an EF SaveChanges interceptor using `TimeProvider`; `IHasTimestamps` is getter-only, entities use private setters.
- Entities: private setters, private parameterless constructor for EF, static `Create` factory with validation.
- Own `User` entity instead of ASP.NET Core `IdentityUser` — keeps Domain framework-free and keeps private setters; `PasswordHasher<T>` from Identity is used only for hashing.
- Password hashing: ASP.NET Core Identity's `PasswordHasher` (PBKDF2-HMAC-SHA512) with the iteration count raised from the default 100,000 to OWASP's 210,000. Considered Argon2id (OWASP's first choice) but it needs a third-party package; Microsoft's hasher is maintained with the framework, and `IPasswordHasher` keeps a later switch to one class.
- Aggregates reference each other by Id only (e.g. `User.TierId`, `TierLimit.Currency`), no navigation properties across aggregates.

## Tooling

- .NET 10 pinned via global.json; dotnet-ef as a local tool.
- Central Package Management (Directory.Packages.props), shared settings in Directory.Build.props, warnings as errors, latest-recommended analyzers, .editorconfig enforced in build.
- Postgres via Docker Compose; secrets in user-secrets and `.env` (gitignored).
- Later: GitHub Actions CI, Testcontainers integration tests, Dockerfile for the API.

## Notes for later phases

- EF configuration: `Currency.Code` is a computed alias of `Id` — call `builder.Ignore(c => c.Code)` and map `Id` to the `code` column.
