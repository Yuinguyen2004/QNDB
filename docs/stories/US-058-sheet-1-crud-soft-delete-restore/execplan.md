# Exec Plan

## Goal

Add minimal core personnel CRUD with soft delete and restore.

## Scope

In scope:

- `deleted_at` soft-delete marker.
- Migration from schema version 1 to 2.
- Create, update, soft delete, restore service.
- Audit for create/update/delete/restore.
- Hide deleted records from list/export.
- CLI smoke commands.

Out of scope:

- Rich UI edit screen.
- Permanent delete.
- Full 93-column database schema.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Data loss or migration.

## Work Phases

1. Add data model and migration.
2. Add service and CLI commands.
3. Update list/export filters.
4. Add tests and smoke.
5. Update Harness.

## Stop Conditions

Pause for human confirmation if:

- Soft delete would remove data from the database.
- Migration cannot preserve existing records.
