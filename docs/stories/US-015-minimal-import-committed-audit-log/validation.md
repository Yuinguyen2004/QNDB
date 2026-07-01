# Validation

## Proof Strategy

Prove the official-template pipeline appends exactly one import committed audit record after commit.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | Run pipeline and assert audit row action, entity type, entity id, and summary. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Performance | Not in scope. |
| Logs/Audit | Product audit log row is asserted in SQLite. |

## Fixtures

- Official workbook `QNDB_đợt_2_final.xlsx`.
- Temp SQLite database.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-015
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 46 tests.
- `scripts/bin/harness-cli story verify US-015` passed with `dotnet test ReserveForce.sln`.
- The pipeline integration test asserts the `IMPORT_COMMITTED` audit row action, entity type, entity id, and summary.
