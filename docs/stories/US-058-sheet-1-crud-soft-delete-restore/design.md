# Design

## Domain Model

Add nullable `QuanNhan.DeletedAt`. Null means active; non-null means soft deleted.

## Application Flow

`PersonnelCrudService` validates full name and CCCD, creates or updates core fields, soft deletes by setting `DeletedAt`, and restores by clearing it.

## Interface Contract

CLI:

- `person-create --name <name> [--citizen-id <cccd>]`
- `person-update --id <id> --name <name> [--citizen-id <cccd>]`
- `person-delete --id <id>`
- `person-restore --id <id>`

## Data Model

Add `deleted_at` to `quan_nhan`. Schema version becomes 2.

## UI / Platform Impact

CLI proves behavior before Avalonia edit controls are added.

## Observability

Audit actions: `PERSON_CREATED`, `PERSON_UPDATED`, `PERSON_SOFT_DELETED`, `PERSON_RESTORED`.

## Alternatives Considered

1. Hard delete. Rejected for pilot data safety.
