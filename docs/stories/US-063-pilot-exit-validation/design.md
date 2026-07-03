# Design

## Domain Model

No schema change for exit validation.

## Application Flow

Final smoke uses the fake pilot workbook and an encrypted SQLite database:

1. Review fake workbook with a user-supplied passphrase.
2. Commit reviewed batch.
3. Run masked personnel listing.
4. Run CRUD soft delete/restore.
5. Create backup, list backup integrity, and export workbook.
6. Check privacy and openability.

## Interface Contract

No new public command beyond passphrase support on existing CLI database commands.

## Data Model

No schema change.

## UI / Platform Impact

Avalonia exposes a masked passphrase field, uses it when opening the database, and disables database commands until a non-empty passphrase is present.

## Observability

Harness story evidence and trace record the final validation result.

## Alternatives Considered

1. Claim completion from story matrix alone: rejected because the objective requires a requirement-by-requirement audit.
