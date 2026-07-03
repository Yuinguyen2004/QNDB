# Exec Plan

## Goal

Add the smallest durable schema versioning path that protects pilot databases before upgrades.

## Scope

In scope:

- Schema metadata table.
- Current schema version marker.
- Backup before upgrading a file-backed older database.
- Tests for new database and old database upgrade.

Out of scope:

- Complex migration framework.
- Data-transform migrations for sheet 1 mapping.
- User-facing migration UI.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Data loss or migration.

## Work Phases

1. Add schema migration runner.
2. Reuse existing backup metadata and audit path.
3. Cover current and old database cases.
4. Run validation and update Harness.

## Stop Conditions

Pause for human confirmation if:

- A migration would delete or rewrite user data.
- Backup cannot be created before version change.
