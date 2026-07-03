# Overview

## Current Behavior

Restore works only for backups already recorded in `import_backup`. Preflight checks hash and SQLite openability, but not the app schema marker.

## Target Behavior

The pilot can restore an app-created or external `.rfbackup` file only after encrypted SQLite openability and schema marker checks pass. Restore still requires explicit confirmation and creates a `BEFORE_RESTORE` backup before mutation.

## Affected Users

- Single local desktop/CLI operator.

## Affected Product Docs

- `docs/product/official-excel-template.md`

## Non-Goals

- No cloud restore.
- No role-based restore approval.
- No broad backup format migration.
