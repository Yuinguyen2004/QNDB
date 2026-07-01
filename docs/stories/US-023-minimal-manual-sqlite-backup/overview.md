# US-023 Minimal Manual SQLite Backup

## Status

implemented

## Lane

high-risk

## Product Contract

A manual backup can be created for a file-backed SQLite database with metadata, hash verification, and `BACKUP_CREATED` audit.

## Scope

- Create a SQLite-native manual `.rfbackup`.
- Store backup metadata with `backup_type = MANUAL`.
- Verify the stored backup hash.
- Append one backup-created audit row.

## Out Of Scope

- Backup UI.
- Restore workflow.
- Backup encryption.
