# Validation

## Proof Strategy

Prove the pipeline creates a `.rfbackup` before personnel rows are committed.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | Run official workbook pipeline, verify backup file exists, open backup SQLite DB, assert no `quan_nhan` rows in backup while final DB has imported rows. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Performance | Not in scope. |
| Logs/Audit | Product audit log not in scope. |

## Fixtures

- Official workbook `QNDB_đợt_2_final.xlsx`.
- Temp SQLite database.
- Temp backup directory.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-014
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 46 tests.
- `scripts/bin/harness-cli story verify US-014` passed with `dotnet test ReserveForce.sln`.
- The integration test opens the generated `.rfbackup` and verifies it contains staged rows but no committed `quan_nhan` rows.
