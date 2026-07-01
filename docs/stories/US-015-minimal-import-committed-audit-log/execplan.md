# Exec Plan

## Goal

Record the smallest useful product audit entry for completed official-template import.

## Scope

In scope:

- Minimal `audit_log` table mapping.
- `IMPORT_COMMITTED` append after pipeline commit.
- Integration proof.

Out of scope:

- Hash-chain.
- User actor.
- Audit UI.
- Per-row audit entries.
- Backup-created audit entry.

## Risk Classification

Risk flags:

- Audit/security.
- Data model.
- Existing behavior.

Hard gates:

- Audit/security.

## Work Phases

1. Discovery.
2. Design.
3. Validation planning.
4. Implementation.
5. Verification.
6. Harness update.

## Stop Conditions

Pause for human confirmation if:

- Hash-chain becomes mandatory for this slice.
- User identity is required before audit entry creation.
- Existing import behavior must be weakened.
