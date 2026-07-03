# Validation

## Proof Strategy

Prove ViewModel commands execute the happy path and run an Avalonia launch smoke.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | ViewModel review, commit, edit, delete, restore commands. |
| Integration | Commands mutate SQLite through existing services. |
| E2E | Avalonia launch smoke. |
| Platform | Desktop process starts without stderr. |
| Logs/Audit | Existing service tests cover audit rows. |

## Fixtures

- Official workbook fixture.
- Temporary SQLite database.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-059
timeout 8s dotnet run --project src/ReserveForce.App
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 102 tests.
- `scripts/bin/harness-cli story verify US-059` passed.
- ViewModel tests prove review-only import leaves no personnel writes, commit latest pending batch imports 285 personnel, and CRUD commands create/update/soft-delete/restore.
- Avalonia launch smoke stayed running until timeout with no stderr.
- Codex Security scan is still pending because the setup workspace requires Start scan.
