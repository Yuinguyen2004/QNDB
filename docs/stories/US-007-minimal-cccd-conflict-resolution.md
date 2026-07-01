# US-007 Minimal CCCD Conflict Resolution

## Status

implemented

## Lane

normal

## Product Contract

The app records a user decision for a staged CCCD conflict and prevents keep-existing or skip-row decisions from creating duplicate personnel.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`

## Acceptance Criteria

- A pending `CITIZEN_ID_EXISTS` conflict can be resolved as `KEEP_EXISTING`.
- A pending `CITIZEN_ID_EXISTS` conflict can be resolved as `SKIP_IMPORT_ROW`.
- Resolved keep-existing and skip-row conflicts do not write the staged row during minimal create-only commit.
- Non-conflicting rows still commit.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: conflict resolution fields and personnel counts.
- API: `MinimalConflictResolver`.
- Tables: minimal `import_conflict` fields for `resolved_action` and `resolved_at`.
- Domain rules: no automatic overwrite; `UPDATE_FROM_IMPORT`, field merge, UI, audit, and AI explanation stay out of scope.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-007 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | SQLite resolver and commit-skip tests. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before conflict review UI exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 36 tests.
- `scripts/bin/harness-cli story verify US-007` passed with `dotnet test ReserveForce.sln`.
