# Design

## Domain Model

Add minimal `AuditLog` with action, entity type, entity id, summary, and timestamp fields.

## Application Flow

`OfficialTemplateImportPipeline` appends `IMPORT_COMMITTED` after summary refresh, using the import batch as the audited entity.

## Interface Contract

No UI or public API is added.

## Data Model

Map existing schema table `audit_log`. Hash-chain and actor user stay nullable/out of scope.

## UI / Platform Impact

None.

## Observability

Product audit log gets one entry per completed minimal pipeline run.

## Alternatives Considered

1. Audit inside `MinimalImportCommitter`: rejected because pipeline completion includes summary refresh.
2. Full audit hash-chain now: rejected because restore/history UI and user identity are not present.
