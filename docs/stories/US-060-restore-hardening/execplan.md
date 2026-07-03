# Exec Plan

## Goal

Harden restore for app-created and external backup files.

## Scope

In scope:

- Schema marker check during restore preflight.
- External backup file registration after preflight.
- CLI restore by `--backup-file`.
- Before-restore backup remains mandatory.
- Tests and CLI smoke.

Out of scope:

- New backup browser UI.
- Multi-user approval.

## Risk Classification

Risk flags:

- Data model.
- Audit/security.
- Existing behavior.
- Weak proof.

Hard gates:

- Data loss or migration.
- Audit/security.

## Work Phases

1. Discover current restore path.
2. Add the smallest preflight/schema hardening.
3. Reuse existing restore service for external files.
4. Verify with tests, CLI smoke, Harness.

## Stop Conditions

Pause if restore would require weakening confirmation, backup-before-restore, encryption, or schema checks.
