# Validation

## Proof Strategy

Prove that a new database gets the current schema version and that an older file-backed database is backed up before the version marker changes.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | New database stores current schema version. |
| Integration | Old version database creates `BEFORE_MIGRATION` backup and audit before upgrade. |
| E2E | Not in this story. |
| Platform | `dotnet test` exercises SQLite file-backed backup path. |
| Logs/Audit | Backup audit uses existing `BACKUP_CREATED` path. |

## Fixtures

- Temporary SQLite database.
- Temporary backup directory.

## Commands

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-054
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed: 86 tests.
- CLI status/schema smoke passed against a temporary database and created `schema_version|1`.
- New database test proves current schema version is written without a migration backup.
- Old database test proves `BEFORE_MIGRATION` backup and `BACKUP_CREATED` audit are recorded before the schema version is upgraded.
- Codex Security scan is still pending because the setup workspace requires Start scan.
