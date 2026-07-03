# Design

## Domain Model

No business entity changes.

## Application Flow

Callers can run `DatabaseSchemaMigrator.MigrateAsync` after constructing the database context. The runner creates the EF schema if needed, ensures the metadata table exists, and stores the current schema version.

## Interface Contract

No new UI or CLI command in this story.

## Data Model

Add `schema_metadata(key TEXT PRIMARY KEY, value TEXT NOT NULL, updated_at TEXT NOT NULL)`.

## UI / Platform Impact

None in this slice.

## Observability

Before an older file-backed database is upgraded, a `BEFORE_MIGRATION` backup row and `BACKUP_CREATED` audit row are recorded through the existing backup service.

## Alternatives Considered

1. Full EF migrations. Rejected for this slice because current schema is still small and the pilot only needs a durable marker plus backup gate.
