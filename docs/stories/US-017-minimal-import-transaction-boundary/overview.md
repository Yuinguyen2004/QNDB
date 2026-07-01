# US-017 Minimal Import Transaction Boundary

## Status

implemented

## Lane

high-risk

## Product Contract

Minimal import commit writes are atomic: a commit failure leaves no partial personnel rows, row outcomes, or imported batch status.

## Scope

- Wrap `MinimalImportCommitter.CommitAsync` writes in one SQLite transaction.
- Prove rollback with a database constraint failure.

## Out Of Scope

- Full pipeline transaction.
- Retry system.
- Failure UI.
