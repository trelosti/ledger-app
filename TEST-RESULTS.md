# Test results

Run on 24 December 2026 against commit `14cbdf9`. **All 135 automated tests passed.**

Environment: Docker 29.1.3 on Windows 11, 16 CPUs and 16 GB of memory available to Docker.

## Automated tests

```sh
docker compose -f compose.test.yaml up --build -d tests
```

| Suite | What it checks | Passed | Failed |
| --- | --- | ---: | ---: |
| Domain | Balance rules, status changes, amounts and references | 30 | 0 |
| API | HTTP API with a real PostgreSQL database | 55 | 0 |
| Frontend | Euro amounts and reference validation | 40 | 0 |
| Browser | Complete user scenarios in Chromium | 10 | 0 |
| **Total** | | **135** | **0** |

### API tests in detail

| Area | Tests | What is confirmed |
| --- | ---: | --- |
| Create | 31 | Funds are reserved once; replays, conflicts, insufficient funds and invalid input are handled |
| Commit and unwind | 10 | Balances change correctly; repeats have no effect; final states cannot change |
| Queries | 3 | Opening balance is €1,000.00; history is complete and ordered |
| Concurrency | 4 | Ten simultaneous requests never overspend or apply an operation twice |
| Recovery | 3 | State survives a restart; a failed write changes nothing; lost connections are restored |
| Logging | 3 | Applied, repeated and rejected operations appear in the logs |
| Load | 1 | 1,000 transactions with 10 clients stay within the time limit |

### Browser scenarios

1. Create a suspense and still see it after a refresh.
2. Commit an active suspense.
3. Unwind an active suspense.
4. See a clear error when funds are insufficient.
5. See a clear error for a malformed amount.
6. See the real status when another client acted first.
7. Never see outdated balances when the ledger is unreachable.
8. See an invalid reference explained next to its field, with nothing sent.
9. See server rejections next to the field they concern.
10. See a confirmation for each operation, and a notice when it is a repeat.

## Additional manual checks

These used temporary scripts that are not part of the repository.

| Check | Result |
| --- | --- |
| API contract and the BRD example, 36 checks | All passed |
| 1,595 requests from 10 clients, up to 1,000 transactions | 95% within 77 ms, slowest 160 ms, no failures (limit: 95% within 5 s) |
| PostgreSQL process and API container killed under load | 4,103 acknowledged transactions, none lost, balances consistent |
| `docker compose down`, then `up` | Balances and history preserved |
| Database stopped | `503` after about 10 seconds; normal work resumed when it returned |
| Row lock removed on purpose | Two concurrency tests failed, so they do detect this fault |

The contract, load and crash checks ran on commit `2edd219`; the last three ran earlier in development. Only the web interface has changed since `2edd219`.

## Limits of these results

- The load and crash checks used a test database held in memory. Response times on a disk will be higher. The crash check covers a killed process, not a power failure.
- Everything was run on one Windows machine with Docker Desktop. Linux and macOS were not tested.
