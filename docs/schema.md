# Cibdo — Database Schema (v1)

## Conventions

- All IDs are `uuid` (UUID v7, generated in .NET with `Guid.CreateVersion7()`).
- All times are `timestamptz`, stored in UTC (`DateTimeOffset` with zero offset in .NET).
- All money is `bigint` in minor units (1.50 AZN = 150). `currencies.decimal_places` says how to read it.
- Status, type, role and direction columns are `text` with a CHECK on allowed values, mapped from C# enums stored as strings.
- Table and column names are snake_case (EFCore.NamingConventions).
- Ledger relationships use `ON DELETE RESTRICT`. Only `refresh_tokens` cascades with its user.
- Index every foreign key column (Postgres doesn't do it automatically).

---

## users

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK |
| username | varchar(30) | unique, stored lowercase |
| email | varchar(254) | unique, stored lowercase |
| phone | varchar(20) | nullable, unique |
| password_hash | text | ASP.NET Core `PasswordHasher<T>` |
| role | text | User, Admin |
| status | text | Active, Suspended |
| tier_id | uuid | FK → tiers, restrict |
| failed_login_attempts | integer | default 0, ≥ 0; reset on successful login and when a lockout starts |
| locked_until | timestamptz | nullable; login is refused until this time (set after 5 failed attempts, for 15 minutes) |
| created_at | timestamptz | |
| updated_at | timestamptz | nullable |

## tiers

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK |
| name | varchar(50) | unique |

## tier_limits

| Column | Type | Notes |
|---|---|---|
| tier_id | uuid | FK → tiers |
| currency | char(3) | FK → currencies |
| max_per_transfer | bigint | > 0 |
| daily_max | bigint | > 0 |

- PK: (tier_id, currency)

## currencies

| Column | Type | Notes |
|---|---|---|
| code | char(3) | PK, ISO 4217, e.g. AZN |
| decimal_places | smallint | |
| is_active | boolean | |

## refresh_tokens

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK |
| user_id | uuid | FK → users, cascade, indexed |
| token_hash | text | unique; SHA-256 of the token, the raw token is never stored |
| family_id | uuid | indexed; same for every token in one rotation chain (one login) |
| replaced_by_token_id | uuid | nullable, unique, FK → refresh_tokens; the token this one was rotated into |
| created_at | timestamptz | |
| expires_at | timestamptz | > created_at |
| used_at | timestamptz | nullable; when it was rotated. A used token showing up again means it was stolen: the whole family is revoked |
| revoked_at | timestamptz | nullable; set by logout or reuse detection |

## wallets

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK |
| user_id | uuid | FK → users, restrict, unique (one wallet per user) |
| status | text | Active, Frozen, Closed |
| created_at | timestamptz | |
| updated_at | timestamptz | nullable |

## accounts

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK |
| wallet_id | uuid | nullable (null = system account), FK → wallets, restrict |
| code | varchar(50) | nullable, unique, system accounts only (e.g. `cash-AZN`) |
| currency | char(3) | FK → currencies |
| normal_balance | text | Debit, Credit |
| balance | bigint | ≥ 0, cached; updated in the same DB transaction as entries |
| created_at | timestamptz | |
| updated_at | timestamptz | |

- Unique: (wallet_id, currency)
- CHECK: exactly one of `wallet_id` or `code` is set
- User wallet accounts are **Credit**-normal (liability). The cash account is **Debit**-normal (asset).
- A currency account is created automatically the first time a wallet receives that currency.

## ledger_transactions

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK |
| type | text | Deposit, Withdrawal, Transfer, Reversal |
| status | text | Pending, Completed, Failed, Reversed |
| currency | char(3) | FK → currencies |
| amount | bigint | > 0, the requested business amount (excludes fees) |
| idempotency_key | varchar(100) | |
| initiated_by | uuid | nullable (webhooks, jobs), FK → users |
| provider_reference | varchar(100) | nullable, unique |
| reverses_transaction_id | uuid | nullable, unique, FK → ledger_transactions |
| failure_code | text | nullable, set only when Failed |
| created_at | timestamptz | |
| completed_at | timestamptz | nullable |

- Unique: (initiated_by, idempotency_key)

## entries

Never updated or deleted.

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK |
| transaction_id | uuid | FK → ledger_transactions, restrict |
| account_id | uuid | FK → accounts, restrict |
| direction | text | Debit, Credit |
| amount | bigint | > 0 |
| created_at | timestamptz | |

- Index: (account_id, created_at)
- Index: (transaction_id)

## payment_orders

One row per deposit or withdrawal: our conversation with the payment provider. Transfers have none.

| Column | Type | Notes |
|---|---|---|
| id | uuid | PK, sent to the provider as our reference |
| user_id | uuid | FK → users, restrict |
| type | varchar(20) | Deposit, Withdrawal |
| status | varchar(20) | Pending, Succeeded, Failed |
| currency | char(3) | FK → currencies |
| amount | bigint | > 0 |
| idempotency_key | varchar(100) | |
| provider_reference | varchar(100) | nullable until the provider answers, unique |
| ledger_transaction_id | uuid | nullable, FK → ledger_transactions; set at once for withdrawals, on success for deposits |
| failure_code | varchar(100) | nullable, set only when Failed |
| created_at | timestamptz | |
| updated_at | timestamptz | nullable |
| completed_at | timestamptz | nullable |

- Unique: (user_id, idempotency_key)

## processed_webhooks

Ids of webhooks already handled, so a repeated delivery does nothing.

| Column | Type | Notes |
|---|---|---|
| id | varchar(100) | PK, the `webhook-id` header |
| received_at | timestamptz | |

---

## Later phases

| Table | When |
|---|---|
| audit_log | Admin phase |
| outbox_messages | After transfers and tests |
| fee_rules + `fee_amount` column + `fees-XXX` system accounts | Fees (post-v1) |
| exchange records + rates | Currency exchange (post-v1) |

---

## Rules enforced in code (inside the DB transaction)

1. Total debits equal total credits for every ledger transaction.
2. Every entry's account currency equals the transaction currency.
3. Balance update: if entry direction equals the account's normal balance, add; otherwise subtract.
4. Lock both accounts with `SELECT ... FOR UPDATE`, lower ID first.
5. A Frozen or Closed wallet can't send or receive.
6. A wallet can be closed only when all its balances are zero.

## Flows

| Flow | Debit | Credit |
|---|---|---|
| Deposit 50 (on webhook confirm) | cash 50 | user wallet 50 |
| Withdraw 30 (at request; Pending until webhook) | user wallet 30 | cash 30 |
| Transfer 20, A → B | A's wallet 20 | B's wallet 20 |
| Failed withdrawal | Reversal transaction with opposite entries | |
| Transfer 100 with fee 5 (post-v1) | sender 105 | receiver 100, fees-AZN 5 |
