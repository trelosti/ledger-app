# Simplified Ledger

A single EUR ledger with a .NET 10 API, a Next.js frontend and PostgreSQL. Money can be reserved (suspense), then either committed or unwound.

## Run

Only Docker with Compose is required.

```sh
docker compose up --build -d
```

- Frontend: http://localhost:3000
- API: http://localhost:8080

`docker compose down` followed by `docker compose up -d` keeps the ledger.

## Start with a clean ledger

This deletes all recorded data and restores the €1,000.00 opening balance:

```sh
docker compose down -v
docker compose up --build -d
```

## Test

The tests use a separate Compose project with a temporary database and never touch the ledger above.

```sh
docker compose -f compose.test.yaml up --build -d tests
```

The command builds everything, runs the backend, frontend and browser tests, and waits for them. Exit code 0 means every suite passed; otherwise it names the failed suite. The first run downloads the Playwright image, which is large.

Reports are written to `test-results/`: TRX in `backend/`, JUnit XML in `frontend.xml` and `browser.xml`. To see the output or clean up:

```sh
docker compose -f compose.test.yaml logs backend-tests frontend-tests browser-tests
docker compose -f compose.test.yaml down -v
```

The latest results are summarised in [TEST-RESULTS.md](TEST-RESULTS.md).

To run a single suite, name it instead, for example `docker compose -f compose.test.yaml run --rm --build backend-tests`.

## Design

- **Modular monolith.** `Host` runs one module, `Ledger`, split into `Domain`, `Application`, `Infrastructure` and `Api` projects. Balances and suspenses must change together, so they stay in one module.
- **Domain rules in the domain.** `LedgerAccount` and `Suspense` decide every balance and status change and have no framework dependencies.
- **One lock per write.** Each write locks the single account row with `SELECT … FOR UPDATE`, then reads the suspense, applies the rules and saves both in one transaction. Writes therefore run one at a time. Database constraints back up the balance rules.
- **Idempotency by reference.** The existing reference is checked before funds, so a replay succeeds even when nothing is available.
- **Recovery.** Success is returned only after the database commit. Lost connections are retried, which is safe because every operation is idempotent.
- **Opening balance in the first migration.** It is inserted exactly once per database, so restarts cannot reset it.
- **No message broker.** There is one module, no external consumer, and responses must reflect completed operations.
- **Same-origin frontend.** Next.js proxies `/api/*` to the API, so CORS is not needed.

## API behaviour beyond the contract

- References are 1–100 characters from `A-Z a-z 0-9 . _ ~ -`, case-sensitive. `.` and `..` are not allowed.
- Transactions are listed newest first.
- Errors are `application/problem+json` with a stable `code` and a readable `detail`.
- An unavailable database gives `503`.

## Requirement mapping

Integration tests are in `backend/tests/Ledger.IntegrationTests`, domain tests in `backend/tests/Ledger.UnitTests`, browser tests in `e2e/tests`.

| Requirement | Implementation | Verification |
| --- | --- | --- |
| BR-01, BR-06 | `LedgerAccount.Reserve`, `ck_accounts_balances` | `LedgerAccountTests`, `CreateSuspenseTests` |
| BR-02, BR-03, BR-07 | `LedgerAccount.Unwind`, `LedgerAccount.Commit` | `LedgerAccountTests`, `FinalizeSuspenseTests` |
| BR-04 | `Suspense`, `ListSuspensesHandler` | `LedgerQueryTests` |
| BR-05 | `TransactionReference`, `Money`, `CreateSuspenseRequest` | `ValueObjectTests`, `CreateSuspenseTests` |
| BR-08 | `CreateSuspenseHandler`, `Suspense.TransitionTo` | `CreateSuspenseTests`, `FinalizeSuspenseTests` |
| BR-09 | `LedgerStore.ExecuteExclusiveAsync` | `ConcurrencyTests` |
| BR-10, NFR-01 | `LedgerStore`, `ledger-data` volume | `ResilienceTests`; `down`/`up` and killed containers checked manually |
| NFR-02 | Single-row lock, indexed lookups | `LoadTests` |
| NFR-03 | `CreateSuspenseRequest`, `LedgerExceptionHandler` | `CreateSuspenseTests`, `ResilienceTests` |
| NFR-04 | `LedgerOperationRunner`; view with `docker compose logs api` | `DiagnosticsTests` |
| FR-01 to FR-05 | `frontend/components`, `frontend/lib` | `ledger.spec.ts`, `money.test.ts`, `reference.test.ts` |

## Known limitations

- Writes are serialized, which suits one small ledger but limits write throughput.
- The transaction list is not paginated.
- The page updates after its own operations and on refresh, not when another client changes the ledger.
- While the database is down, a request takes about 10 seconds to return `503`.
- Database credentials are fixed in the Compose file. The database port is not published.
