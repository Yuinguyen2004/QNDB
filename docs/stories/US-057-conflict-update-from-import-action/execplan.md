# Exec Plan

## Goal

Add the minimal real update action for import conflicts.

## Scope

In scope:

- Accept `UPDATE_FROM_IMPORT` in conflict resolver.
- Commit updates existing `QuanNhan` full name from staged sheet 1 raw JSON.
- Mark updated row outcome.
- Write `PERSON_UPDATED` audit with changed fields.
- Add CLI action for conflict resolution.

Out of scope:

- Field-by-field merge.
- UI diff rendering.
- Updating sheet 4/5 data.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Audit/security.

## Work Phases

1. Extend resolver.
2. Extend commit.
3. Add CLI resolve command.
4. Add tests and smoke.
5. Update Harness.

## Stop Conditions

Pause for human confirmation if:

- Update would overwrite fields not represented in the staged row.
- Audit cannot show changed fields.
