# Exec Plan

## Goal

Expose the pilot workflow in the existing Avalonia surface without adding a new navigation framework.

## Scope

In scope:

- Review-only import command.
- Commit latest pending batch command.
- Core personnel edit/create/soft-delete/restore controls.
- Tests for ViewModel commands.
- Avalonia launch smoke.

Out of scope:

- Full conflict review table.
- File dialogs beyond existing path inputs.
- Passphrase UI.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Audit/security.

## Work Phases

1. Extend ViewModel.
2. Extend XAML.
3. Add tests and smoke.
4. Update Harness.

## Stop Conditions

Pause for human confirmation if:

- UI command can commit without an existing pending batch.
- Personnel edit leaks raw CCCD in list output.
