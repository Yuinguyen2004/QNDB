# Exec Plan

## Goal

Add the smallest real review-before-commit workflow for imports.

## Scope

In scope:

- Review-only staging/scanning/conflict detection.
- Confirmed commit of reviewed batch.
- Backup before reviewed commit.
- CLI smoke path for review and commit.
- Tests proving review-only does not write personnel.

Out of scope:

- Avalonia review UI.
- Conflict update action.
- Removing legacy one-command import.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Data loss or migration.

## Work Phases

1. Split pipeline into review and commit steps.
2. Add CLI review-only and confirmed commit.
3. Add tests and smoke.
4. Update Harness.

## Stop Conditions

Pause for human confirmation if:

- Commit could run without explicit confirmation.
- Review-only creates personnel records.
