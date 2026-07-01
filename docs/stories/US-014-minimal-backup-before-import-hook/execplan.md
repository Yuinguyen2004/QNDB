# Exec Plan

## Goal

Create the smallest reliable backup-before-import hook for the current minimal pipeline.

## Scope

In scope:

- SQLite-native backup file creation.
- Pipeline hook before commit.
- Integration proof that backup precedes personnel writes.

Out of scope:

- Encryption.
- Restore.
- Backup history.
- Audit log.
- UI.
- Transaction wrapper.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Weak proof.

Hard gates:

- Backup/restore boundary.

## Work Phases

1. Discovery.
2. Design.
3. Validation planning.
4. Implementation.
5. Verification.
6. Harness update.

## Stop Conditions

Pause for human confirmation if:

- Backup requires changing storage architecture.
- Validation would require weakening the before-commit proof.
- Restore or encryption scope becomes mandatory for this slice.
