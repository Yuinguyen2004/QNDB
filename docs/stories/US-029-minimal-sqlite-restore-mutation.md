# US-029 Minimal SQLite Restore Mutation

## Status

implemented

## Lane

high-risk

## Product Contract

A verified SQLite backup can be restored into the current file-backed database after creating a before-restore backup.

## Scope

- Run restore preflight before mutation.
- Create a `BEFORE_RESTORE` backup of the current database.
- Restore using SQLite native backup API.

## Out Of Scope

- Restore confirmation UI.
- Restore audit log.
- Preserving backup metadata across full database replacement.

## Validation

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-029
```

## Evidence

- `dotnet test ReserveForce.sln` passed: 59 tests.
- Restore test proves the current file-backed SQLite database is replaced by a verified backup after a `BEFORE_RESTORE` backup is created.
