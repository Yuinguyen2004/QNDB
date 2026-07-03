# Design

## Domain Model

No domain changes.

## Application Flow

Buttons call the existing import pipeline and personnel CRUD services. The latest pending import batch is committed explicitly.

## Interface Contract

Existing single-window UI gets additional controls for review, commit, and personnel edit actions.

## Data Model

No schema changes.

## UI / Platform Impact

Avalonia desktop surface now carries the pilot happy path.

## Observability

Mutating commands reuse existing audit-writing services.

## Alternatives Considered

1. Build a multi-screen workflow. Rejected for this slice; the current one-window MVP can carry the pilot path with less churn.
