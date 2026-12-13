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
- `IUnitOfWork.BeginTransactionAsync` returns a small `IDatabaseTransaction` (commit, and roll back on dispose), so the Application layer can group several writes and row locks without knowing EF Core. Used when one command does more than one write (a set-based `ExecuteUpdate` plus `SaveChanges`) or needs row locks. A retrying execution strategy (`EnableRetryOnFailure`) is not used, because it can't replay transactions started by hand.

## Database

- PostgreSQL (not MSSQL) — also useful for the planned move to Java.
- UUID v7 IDs generated in .NET; snake_case names; enums stored as strings.
- `ON DELETE RESTRICT` on ledger relationships — money history is never deleted by a side effect.
- Wallets separated from accounts — a wallet is the user-facing product (freeze/close in one place), accounts are ledger concepts.

## Architecture

- Clean Architecture: Domain ← Application ← Infrastructure / Api.
- CQRS with the source-generated `Mediator` library (martinothamar, MIT) instead of MediatR: no license key (MediatR 13+ is commercial with a free tier that needs a key), and handlers are discovered at build time, so a missing handler is a compile-time warning instead of a runtime error. Registered as Scoped because handlers use the scoped DbContext.
- Repositories per aggregate root for commands (e.g. `IWalletRepository.GetByUserIdAsync`, `IAccountRepository.GetForUpdateAsync`), with `IUnitOfWork.SaveChangesAsync` to commit; no generic `IRepository<T>`. Reasons: the row-locking SQL lives in one place instead of every money handler, a repository always loads a whole aggregate (no forgotten `Include`), and handlers read as business steps without EF types. Reads (history, lists) skip repositories and query directly. Interfaces live in Domain next to their aggregate, implementations in Infrastructure.
- Read side: Application defines read interfaces per area (`IWalletQueries`, `ICurrencyQueries`) that return response records; Infrastructure implements them with `AsNoTracking()` and a `Select` projection, so each read is one SQL query with only the columns the response needs. Repositories stay on the command side, where whole tracked aggregates are needed. Considered reusing repositories for reads (they load full tracked aggregates and can't serve screens that span aggregates, such as history) and Dapper (a second data-access library; to be reconsidered at transaction history, the heaviest read).
- Light DDD: rich entities, value objects (Money), aggregates (Currency, Tier+TierLimits, User, Wallet, Account, LedgerTransaction+Entries), domain errors. No strategic DDD — one bounded context.
- Wallet and Account are separate aggregates, not one. System accounts (e.g. `cash-AZN`) belong to no wallet, and a transfer changes only two accounts: as its own aggregate, Account lets a transfer load and lock exactly the two rows it changes. As one Wallet+Accounts aggregate, every transfer would load all currency accounts of the wallet, and a USD transfer would block an unrelated AZN transfer of the same user. Rules that need both (a frozen wallet can't send, close only at zero balances) are checked in the handler, which loads both.
- Domain folders grouped by aggregate (Users/, Wallets/, Ledger/...), shared building blocks in Common/.
- Result pattern for expected failures; exceptions only for programming bugs.
- Error codes use `Area.Name` format (e.g. `Money.NegativeAmount`); `ErrorType` maps to HTTP status in the API layer.
- Timestamps set by an EF SaveChanges interceptor using `TimeProvider`; `IHasTimestamps` is getter-only, entities use private setters.
- Entities: private setters, private parameterless constructor for EF, static `Create` factory with validation.
- Own `User` entity instead of ASP.NET Core `IdentityUser` — keeps Domain framework-free and keeps private setters; `PasswordHasher<T>` from Identity is used only for hashing.
- Password hashing: ASP.NET Core Identity's `PasswordHasher` (PBKDF2-HMAC-SHA512) with the iteration count raised from the default 100,000 to OWASP's 210,000. Considered Argon2id (OWASP's first choice) but it needs a third-party package; Microsoft's hasher is maintained with the framework, and `IPasswordHasher` keeps a later switch to one class. A hash made with an older iteration count is upgraded at the next successful login, the only moment the plain password is available (the hasher reports `SuccessRehashNeeded`).
- Aggregates reference each other by Id only (e.g. `User.TierId`, `TierLimit.Currency`), no navigation properties across aggregates.
- Minimal APIs instead of controllers.
- Errors leave the API as RFC 9457 ProblemDetails through one `ToProblem()` helper: `ErrorType` picks the status (Validation 400, Unauthorized 401, Forbidden 403, NotFound 404, Conflict 409, anything else 500) and the error code goes into a `code` field. Validation errors also get an `errors` field grouped by property, built inside `ProblemHttpResult` so endpoints keep a single error result type.
- Unexpected exceptions and empty error responses also leave as ProblemDetails. Outside Development, `UseExceptionHandler` returns a 500 without the stack trace; Development keeps the developer exception page, which answers JSON clients with ProblemDetails too. `UseStatusCodePages` adds a body to error responses that have none, such as the 401 from the token check or a 404 for an unknown route.
- Validation: FluentValidation validators run in a Mediator pipeline behavior before every handler, so all invalid fields come back in one 400. Failures are returned as a `Result` holding a `ValidationError`, not thrown as exceptions, so errors travel one way through the app. The behavior creates the typed failure through `IFailureFactory<T>`, a static abstract interface member, instead of reflection. Domain checks in `Create` methods stay as the last line of defense.
- Password policy lives in the validator, not the domain, because the domain only ever sees the hash: 8 to 128 characters with an uppercase letter, a lowercase letter, a digit and a symbol. NIST's current guidance favors length over composition rules; the classic rules were chosen because users and banks in the region expect them. The rules live in one shared FluentValidation rule (`PasswordRules`) used by register and change password, so the two can't drift apart.
- Uniqueness: handlers check first (friendly errors), the unique indexes are the guarantee. Infrastructure turns Postgres error `23505` into `UniqueConstraintViolationException`, and the handler re-runs its checks to return the exact error. Mapping index names to errors was rejected because it puts database names into Application.
- Application has no EF Core reference; only Infrastructure knows EF and Npgsql.
- Mapping between requests, commands and responses is written by hand. The mappings are few and small, so a library would add a dependency for little gain, and explicit code is easy to read and debug. Reads will project straight from the database into response records. Mapperly (source-generated, warns about unmapped members at build time) is the choice if mappings grow large.

## Authentication

- Login with username or email. An unknown user, a wrong password and a locked account all return the same 401 `Auth.InvalidCredentials` ("The login or password is incorrect, or the account is temporarily locked"), following OWASP ASVS V6.3.8: valid users must not be deducible from messages, status codes or response times. The password is always hashed, against a dummy hash for unknown users, so timing matches. Remaining difference: a wrong password on a real account also writes the failure counter, a few milliseconds against a hash of about a hundred; rate limiting further limits how much an attacker can measure. Considered a clear "account locked" message (friendlier) and rejected it because it confirms the account exists.
- A successful login revokes the session the browser already had: the old refresh cookie is sent to `/api/auth/login` too, so its family is revoked before new tokens are issued. Follows OWASP's session fixation guidance (invalidate the existing session on sign-in, issue a new one) and stops logins from the same browser leaving orphaned active tokens. Only on success, so a mistyped password doesn't log the user out.
- A suspended account gets 403 `Auth.AccountSuspended`, only after the correct password, because whoever knows the password already knows the account exists.
- Login doesn't apply the registration password rules, only required and max 128 characters, so a future rule change never locks out existing users.
- Lockout on `User`: 5 failed attempts lock the account for 15 minutes; a successful login resets the counter. The current time is passed in, so tests control it.
- A failed attempt (login or change password) is recorded under a row lock: open a transaction, `SELECT ... FOR UPDATE` on the user, reload the latest counter, add one, save, commit. Parallel wrong passwords wait for each other, so none is lost and the lockout can't be dodged by sending guesses at the same moment. The lock is taken only on the failure path and after the slow password check, so normal logins don't wait. Row versioning (`xmin`) with a retry was considered and rejected: the retries clash with each other again, and once they run out the failure is lost, the very bug being fixed.
- Access tokens: JWT, 15 minutes. Refresh tokens: 7 days.
- Signing: RS256 with a JWKS endpoint (`/.well-known/jwks.json`) and a `kid` in every token. HS256 was considered and is fine when one service issues and verifies tokens; RS256 was chosen because other services can verify tokens with the public key alone and keys can rotate without logging users out. RS256 without a JWKS endpoint would add cost without the benefit.
- Refresh tokens are random and stored only as SHA-256 hashes, so a database leak doesn't hand out working tokens. `RefreshToken.Rotate` marks the old token used, links it to its successor (`replaced_by_token_id`) and keeps the same family. Both `used_at` (when) and `replaced_by_token_id` (by which token) are stored for incident investigation.
- Reuse detection: a used token presented again means it was stolen, so every token in its family is revoked. `Revoke` is idempotent and keeps the first revocation time.
- Token validation accepts RS256 only (`ValidAlgorithms`), so tokens claiming `alg: none` or `alg: HS256` are rejected instead of trusting the header. Clock skew is 30 seconds instead of the default 5 minutes. Inbound claim mapping is off, so code reads `sub`, `preferred_username` and `role` exactly as written in the token. The username travels in `preferred_username`, the OpenID Connect standard claim, rather than `unique_name`, an older Microsoft convention. Access tokens carry the header `typ: at+jwt` (RFC 9068) and validation accepts only that type (explicit typing, RFC 8725), so no other JWT ever signed with the same key can pass as an access token.
- The JWKS endpoint (`/.well-known/jwks.json`) is anonymous, publishes only `kty`, `kid`, `use`, `alg`, `n` and `e` for every configured key, and is cacheable for 1 hour.
- Key rotation is enforced in code, because verifiers may cache the JWKS for up to an hour: every key in `Jwt:Keys` has an optional `ActivatesAt`. A key is published in the JWKS as soon as it's configured, but only signs once `ActivatesAt` has passed, and the newest active key signs. `tools/GenerateSigningKey.cs` stores new keys straight into user-secrets (the private key is never printed), picks the next free slot, makes the first key active immediately and every later key active one cache period (1 hour) after it's added. Removing an old key stays manual, once every token it signed has expired; leaving it longer is harmless. Considered a manual `ActiveKeyId` switch, rejected because it relies on a person waiting out the cache period.
- Refresh (`POST /api/auth/refresh`) reads the token from the cookie, so the request has no body and `SameSite=Strict` keeps other sites from triggering it. Unknown, expired, revoked and reused tokens all return 401 `Auth.InvalidRefreshToken`. A suspended user's family is revoked and they get 403, so a suspension takes effect at the next refresh, within 15 minutes.
- Reuse detection follows RFC 9700 (rotation with replay detection): a used token presented again means two parties hold it, so its whole family is revoked. Two exceptions keep two open tabs from logging the user out: requests that overlap in time are caught by optimistic concurrency (Postgres `xmin` as row version), and a used token presented within 30 seconds of its use (`RefreshToken.ReuseGracePeriod`) only gets a 401, with no new tokens and no revocation, so the tab retries with the new cookie the other tab already received. Same idea as Auth0's reuse interval, but stricter, because nothing is issued during the window. Pessimistic locking was not used here: a conflict is rare and the loser can simply retry. Transfers use pessimistic locking because money conflicts must queue, not fail.
- Token transport for the browser: the access token is returned in the JSON body and kept in memory by the SPA; the refresh token is set as a `__Secure-` cookie with `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/auth`, so it's only sent to the auth endpoints and JavaScript can't read it. Following the IETF draft "OAuth 2.0 for Browser-Based Applications": its strongest pattern, a Backend for Frontend where the browser holds no tokens, was considered and not chosen because the API also serves non-browser clients and HttpOnly already keeps the long-lived token out of reach of XSS. A body-based refresh option can be added if a mobile client appears.
- Logout (`POST /api/auth/logout`) revokes the family of the refresh token in the cookie and deletes the cookie, following OWASP ASVS (logout must invalidate the session server-side, not only in the browser). It needs no access token, because that may already be expired, and always returns 204, even without a cookie, so it is idempotent and reveals nothing.
- Logout everywhere (`POST /api/auth/logout-all`) requires a valid access token and revokes every refresh token of the user in one set-based UPDATE.
- `GET /api/users/me` takes the user id from the token's `sub` claim and reads the profile from the database rather than from token claims, so a changed role or status shows at once instead of after the token expires.
- Change password (`POST /api/auth/change-password`) needs a valid access token plus the current password (OWASP ASVS 5.0 V6.2.3), so a stolen access token alone can't take over the account. The new password follows the registration rules and must differ from the current one. A wrong current password counts as a failed login, so the endpoint can't be used to guess passwords; it returns 400 `Auth.InvalidCurrentPassword` rather than 401, which a client would read as an expired session. On success every refresh token of the user is revoked on every device (ASVS V7.4.3 asks for the option; here it always happens, because people change passwords when they suspect a problem) and the current device gets a fresh token pair, like a new login. The revocation and the new hash are saved in one database transaction, so either both happen or neither does. Access tokens already issued to other devices expire within 15 minutes, the usual stateless trade-off.
- Breached-password check on register and change password against Have I Been Pwned's Pwned Passwords range API (NIST SP 800-63B, OWASP ASVS 5.0 V6.2.12), using k-anonymity: only the first 5 hex characters of the password's SHA-1 hash are sent, and the remaining 35 are matched on our server. `Add-Padding: true` pads every response to 800-1,000 entries so its size reveals nothing; padding entries carry a count of 0 and never count as a match. SHA-1 is only the API's lookup key here, never password storage. The check is a FluentValidation async rule that runs only after the other password rules pass, so a weak password never costs an HTTP call, and a rejection tells the user why, as NIST requires. Fail-open: on a timeout (3 seconds) or an error the password is accepted and a warning is logged, because registration shouldn't depend on a third party, and the password still meets the local rules. A request the client cancelled is not treated as a failure. Considered failing closed (nobody could register while HIBP is down) and a bundled common-password list (the composition rules already reject almost all of the top 10,000).
- After logout, an already issued access token keeps working until it expires (at most 15 minutes). This is the standard trade-off of stateless JWTs: revocation happens at the refresh boundary. A denylist checked on every request was considered and rejected because it adds a database lookup to every call.
- Rate limiting with ASP.NET Core's built-in middleware, partitioned by client IP, sliding windows of one minute in six segments: login and register 10 requests, refresh and logout 30 (open tabs refresh on their own), and a global 100 for every endpoint. Rejections return 429 with `Retry-After` and the usual ProblemDetails body (`RateLimit.Exceeded`), instead of the middleware's default 503. The sliding window limiter doesn't report how long to wait, so `Retry-After` falls back to the window length (60 seconds): the longest a client can be blocked, so retrying after it always works. If a future .NET version reports a value, that one is used instead. Lockout protects one account from many guesses; the per-IP limit protects many accounts from one source (password spraying). It does not stop attacks spread over thousands of residential IPs; MFA and breached-password checks are the answer there. The limiter runs before authentication, so requests with a missing or forged token count against the limits too; placed after authorization it would never see them, because authorization ends those requests with a 401 first.
- Rate limiting caveats: behind a reverse proxy every request carries the proxy's IP, so forwarded headers must be configured with the trusted proxies at deployment; counters live in memory per instance, so running several instances needs a shared store such as Redis.

- Planned: change password (logs out every other device), after `GET /api/users/me`; to be researched before building.

## Wallets

- `GET /api/wallets/me` returns the wallet id, its status and its accounts (id, currency, balance), ordered by currency.
- Amounts in JSON are integers in minor units (12550 is 125.50 AZN), like Stripe, Adyen and Square and the same form the database stores, so nothing is ever rounded; transfers will accept amounts the same way. Clients format them with each currency's decimal places from `GET /api/currencies`, which is public reference data. Decimal strings (PayPal style) were considered and rejected to avoid converting back and forth.
- An account in another currency is opened automatically the first time money arrives in that currency (with transfers and deposits) or manually with `POST /api/wallets/me/accounts`, the way Wise lets users open balance accounts. The currency must exist and be active (400 `Currency.NotSupported`), the wallet must be active (409 `Wallet.NotActive`), and a wallet has one account per currency (409 `Account.AlreadyExists`; the unique index on wallet and currency is the guarantee when two requests race).

## Transfers

- Domain operations check every account first and change balances only after all checks pass (`Account.CanApply`, then `Apply`), so a failure on the credit side can never leave the debit applied in memory.
- `POST /api/transfers` with the recipient's username or email, the currency and the amount in minor units. An unknown recipient is a 404: it reveals that a username doesn't exist, as PayPal and Wise do so senders can confirm who they pay; rate limiting slows down scanning.
- The `Idempotency-Key` header is required, following the IETF Idempotency-Key draft and Stripe: missing key → 400, same key with the same data → the original 201 response again, same key with different data → 422. The key is stored on the ledger transaction (unique per user), so no separate table; keys never expire because each one stays with its transfer. Failed transfers (for example insufficient balance) aren't stored, so a retry with the same key tries again.
- Daily limit is a rolling 24 hours, checked inside the account lock so two parallel transfers can't both slip under it. A calendar day was rejected: it allows the full limit at 23:59 and again at 00:01, the same burst problem fixed windows have.
- A note on the transfer ("for dinner") comes with transaction history, the first place it can be shown.
- Until deposits exist, integration tests fund accounts with a test-only helper that writes a real deposit (ledger transaction, debit on the system cash account, credit on the user's account) straight into the database, so the books stay balanced.

## Testing

- Unit tests cover domain rules, validators and pipeline behavior. Integration tests cover everything that crosses HTTP or the database.
- Integration tests run the real API in memory with `WebApplicationFactory<Program>` against a real PostgreSQL 18 started by Testcontainers. EF Core's in-memory provider and SQLite were rejected: they skip Postgres constraints, `xmin` concurrency and `ExecuteUpdate`, which are exactly what these tests need to prove.
- One container and one migration run for the whole test run (an xUnit v3 assembly fixture). Every test creates its own users with random names and never assumes empty tables, so tests run in parallel with no cleanup. Respawn was rejected because seed rows (currencies, system accounts) live in the same tables as test data.
- Black-box: tests call the API over HTTP and read JSON into their own records, never the API's classes, so a renamed field breaks a test the same way it would break the frontend.
- Only what a test can't control is replaced: the breached-password API (a fake that treats `Password1!` as breached), the client IP (a test-only startup filter gives every test client its own address, so rate limits don't leak between tests), the JWT signing key (generated per run) and the clock (`FakeTimeProvider`, for lockout and refresh-token expiry). Clock tests start their own app instance, so moving time can't affect other tests.
- Test clients don't keep cookies. Tests send the refresh cookie themselves, so each test shows exactly which session it uses.
- `xunit.v3.mtp-off` keeps `dotnet test` on VSTest. The default xUnit v3 package switches to Microsoft.Testing.Platform, which `dotnet test` on .NET 10 doesn't run in VSTest mode.

## Frontend

- React + TypeScript with Vite, in `web/` in the same repository. React is the most used and most wanted frontend framework (Stack Overflow 2025 and 2026); Angular (enterprise, heavier) and Blazor (stays in C#, far less demand) were considered. Same repository because one developer changes API and UI together, one link shows the whole product, and same-site deployment keeps the refresh cookie on `SameSite=Strict`. Replaces the earlier plan of vanilla JS.

## Tooling

- .NET 10 pinned via global.json; dotnet-ef as a local tool.
- Central Package Management (Directory.Packages.props), shared settings in Directory.Build.props, warnings as errors, latest-recommended analyzers, .editorconfig enforced in build.
- Postgres via Docker Compose; secrets in user-secrets and `.env` (gitignored).
- GitHub Actions CI on every push and pull request to `main`: `dotnet format --verify-no-changes`, Release build, tests, test results uploaded as an artifact.
- Scalar (MIT) as the interactive API reference in development, on top of the built-in OpenAPI document. The document declares the Bearer scheme, and an operation transformer marks only the endpoints that require authorization, so Scalar asks for the token once and sends it where it is needed.
- DevOps roadmap, in order: Dockerfile for the API (multi-stage, non-root) added to Compose, `/health` endpoint, image published to GitHub Container Registry; Dependabot and CodeQL; Testcontainers integration tests in CI; observability with OpenTelemetry, Grafana, Prometheus and Seq; a real deployment with continuous delivery.
- Kubernetes was considered and postponed: one API and one database don't need an orchestrator. It may be added at the very end as a learning exercise on a local `kind` cluster.

## Notes for later phases

Deferred on purpose and still required, not optional:

- Warn at login when the password appears in a breach, once the frontend can show it. Blocking the login instead would lock owners out of their own accounts.
- At deployment: HSTS (`UseHsts`) outside Development, and `AllowedHosts` set to the real host names instead of `*`.
- Custom `IExceptionHandler` together with Serilog, if logs need more context (user id, trace id) than the default exception handler gives.
- Forwarded headers with the trusted proxy list when the API is deployed behind a reverse proxy, so rate limiting sees real client IPs.
- Redis-backed rate limiting if the API ever runs as more than one instance.
- Cleanup job deleting expired refresh tokens.
- Forgot password, email verification and an email to the owner when an account is locked or the password changes, once email sending exists.
- Two-factor authentication with authenticator-app codes, after transfers work.
- Security audit log (logins, failures, lockouts, token reuse), added together with Serilog.
- `Clear-Site-Data` header on logout, to wipe cookies and storage on shared computers; revisit once the frontend exists (it would also wipe unrelated data such as Scalar settings).
- Refresh token in the response body as an option for non-browser clients (mobile apps), stored by them in the platform's secure storage (iOS Keychain, Android Keystore). Browsers keep the cookie.
- Fully automatic signing key rotation: the app generates, encrypts and stores its own keys in the database and retires old ones on a schedule, the way ASP.NET Core Data Protection manages its key ring. Today the switchover is automatic but starting a rotation and removing old keys are manual.

- Transactional outbox and Kafka, after transfers. Domain events (transfer completed, deposit settled, account locked) are written to an outbox table in the same transaction as the business change. A background publisher polls it with `FOR UPDATE SKIP LOCKED` and sends the events to Kafka (4.x, one KRaft node in compose, no ZooKeeper), keyed by account id so one account's events stay in order. Delivery is at-least-once, so every consumer must be idempotent. Hand-written on Confluent.Kafka rather than MassTransit, whose v9 needs a commercial license. Debezium CDC (reading the Postgres WAL) is the upgrade path if polling ever becomes the bottleneck.
- Notification service in Java: a separate Spring Boot 4.2 service (Java 25, Spring for Apache Kafka) that consumes Cibdo's events and sends emails (Mailpit in compose for development). Own database with an inbox table of processed event ids, retries with backoff and a dead-letter topic for messages that keep failing, integration tests with Testcontainers (Kafka and Postgres). Event contract: CloudEvents envelope with a versioned JSON payload, shared by the .NET and Java sides. It also sends the emails the auth items above need (lockout, forgot password, email verification).

- EF configuration: `Currency.Code` is a computed alias of `Id` — call `builder.Ignore(c => c.Code)` and map `Id` to the `code` column.
