# Design

## Domain Model

`ImportBackup` remains the restore handle. External files are registered as `BackupType = EXTERNAL` only after file preflight passes.

## Application Flow

1. CLI receives `restore --backup-file <path> --confirm`.
2. Preflight opens the file with the current DB passphrase and verifies `schema_metadata.schema_version`.
3. The file is registered in `import_backup` with SHA-256 metadata.
4. Existing `BackupRestoreService.RestoreAsync(id)` runs the normal hash check, creates `BEFORE_RESTORE`, restores, and writes audit.

## Interface Contract

- Existing: `restore --backup-id <id> --confirm`.
- New: `restore --backup-file <path> --confirm`.
- Exactly one of `--backup-id` or `--backup-file` is required.

## Data Model

No schema change.

## UI / Platform Impact

CLI gains external-file restore. Avalonia existing selected-backup restore remains unchanged.

## Observability

Existing `BACKUP_CREATED` and `RESTORE_COMPLETED` audit records are reused.

## Alternatives Considered

1. Add a separate external restore pipeline: rejected because registering a validated `ImportBackup` lets the existing restore path do the dangerous mutation.
