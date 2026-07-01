# US-022 Minimal Backup Integrity Reason

## Status

implemented

## Lane

high-risk

## Product Contract

Backup integrity verification reports `OK`, `MISSING_FILE`, or `HASH_MISMATCH` while preserving the existing boolean check.

## Scope

- Return a minimal result object from backup integrity verification.
- Keep `VerifyAsync` for callers that only need pass/fail.

## Out Of Scope

- Restore workflow.
- User-facing error messages.
- Recovery actions.
