# Validation

## Proof Strategy

Prove `UPDATE_FROM_IMPORT` updates the existing record, does not create a duplicate, records row outcome, and writes audit diff.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Resolver accepts update action and rejects unsupported actions. |
| Integration | Commit updates existing personnel and writes audit. |
| E2E | CLI resolve-conflict then commit smoke. |
| Platform | Not in this story. |
| Logs/Audit | `PERSON_UPDATED` audit has changed fields JSON. |

## Fixtures

- Existing person with duplicate CCCD.
- Staged sheet 1 row with incoming full name.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-057
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 94 tests.
- `scripts/bin/harness-cli story verify US-057` passed.
- CLI resolve/commit smoke passed: `UPDATE_FROM_IMPORT` updated the existing person to `INCOMING`, row outcome `UPDATED`, `success_rows = 1`, and audit `PERSON_UPDATED`.
- Integration test proves no duplicate person is created for the conflicting CCCD.
- Codex Security scan is still pending because the setup workspace requires Start scan.
