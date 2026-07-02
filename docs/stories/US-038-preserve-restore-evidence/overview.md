# US-038 Preserve Restore Evidence

## Status

implemented

## Lane

high-risk

## Product Contract

After a SQLite restore, the current database still records the `BEFORE_RESTORE` backup created immediately before mutation and a restore audit row.

## Acceptance Criteria

- Restore still runs preflight before mutation.
- Restore still creates a `BEFORE_RESTORE` backup before mutation.
- The restored database retains metadata for that `BEFORE_RESTORE` backup.
- The restored database records a restore audit row.
- Focused test proves the evidence exists after restore.

## Non-Goals

- Restore UI changes.
- Backup encryption.
- Full audit hash chain.
- CRUD, import mapping, or reports.
