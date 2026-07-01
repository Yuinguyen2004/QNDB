# US-019 Minimal Backup Name And Type Metadata

## Status

implemented

## Lane

high-risk

## Product Contract

Pre-import backup metadata stores the generated backup file name and `backup_type = BEFORE_IMPORT`.

## Scope

- Store backup file name on the existing minimal backup metadata row.
- Store backup type for pre-import backups.

## Out Of Scope

- Manual backups.
- Restore backups.
- Backup history UI.
