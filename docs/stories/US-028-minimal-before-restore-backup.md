# US-028 Minimal Before Restore Backup

## Status

implemented

## Lane

high-risk

## Product Contract

A before-restore backup can be created with metadata, hash verification, and `BACKUP_CREATED` audit before any restore mutation exists.

## Scope

- Create a SQLite-native before-restore `.rfbackup`.
- Store `backup_type = BEFORE_RESTORE`.
- Verify the stored backup hash.
- Append one backup-created audit row.

## Out Of Scope

- Restore mutation.
- Restore confirmation UI.
- Restore audit log.

## Validation

```text
dotnet test ReserveForce.sln
scripts/bin/harness-cli story verify US-028
```

## Acceptance Evidence

- `dotnet test ReserveForce.sln` passed 58 tests.
- Before-restore backup test asserts file prefix, metadata type, audit row, and hash verification.
