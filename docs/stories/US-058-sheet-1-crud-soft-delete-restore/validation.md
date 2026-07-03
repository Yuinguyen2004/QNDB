# Validation

## Proof Strategy

Prove mutations update only core fields, deleted records remain in the database but disappear from list/export, and restore makes them visible again.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Name and CCCD validation. |
| Integration | CRUD service audit and soft delete/restore. |
| E2E | CLI create/update/delete/restore smoke. |
| Platform | Not in this story. |
| Logs/Audit | One audit row per mutation. |

## Fixtures

- Temporary SQLite database.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-058
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 100 tests.
- `scripts/bin/harness-cli story verify US-058` passed.
- CLI CRUD smoke passed: create, update, soft delete, list hidden, restore, list visible with masked CCCD.
- Audit smoke recorded `PERSON_CREATED`, `PERSON_UPDATED`, `PERSON_SOFT_DELETED`, and `PERSON_RESTORED`.
- Migration test proves version 1 database gets `deleted_at` before upgrade.
- Export test proves soft-deleted personnel are excluded.
- Codex Security scan is still pending because the setup workspace requires Start scan.
