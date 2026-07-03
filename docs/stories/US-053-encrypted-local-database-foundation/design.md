# Design

## Domain Model

No domain entity changes.

## Application Flow

Callers create `ReserveForceDbContext` through a shared options helper. Pilot callers pass a non-empty passphrase. Existing tests can keep using plain SQLite until UI/CLI passphrase stories switch their surfaces.

## Interface Contract

No new user-facing command or screen in this story.

## Data Model

No schema table changes. The SQLite file itself is encrypted by SQLCipher when a passphrase is supplied.

## UI / Platform Impact

Future Windows pilot package must include SQLCipher native assets. This story proves the runtime path in tests first.

## Observability

No passphrase is logged, printed, persisted, or stored in audit records.

## Alternatives Considered

1. Application-level field encryption. Rejected for this slice because backups and SQLite pages would remain readable.
2. OS keychain. Rejected for pilot foundation because the user chose passphrase entry on each open.
