# US-006 Minimal CCCD Conflict Detection

## Status

implemented

## Lane

normal

## Product Contract

The app detects staged import rows whose CCCD already exists in `quan_nhan` before commit, and unresolved conflicts prevent create-only import.

## Relevant Product Docs

- `DB_SCHEMA_v0.2.md`
- `SPEC_v0.3.md`

## Acceptance Criteria

- Existing `quan_nhan.citizen_id_normalized` matching a staged row creates `import_conflict`.
- Conflict uses `conflict_type = CITIZEN_ID_EXISTS` and `status = PENDING`.
- Rows with pending conflicts are skipped by minimal commit.
- Non-conflicting rows still commit.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: conflict counts and commit counts.
- API: `StagedCccdConflictDetector`.
- Tables: minimal `import_conflict`.
- Domain rules: user resolution is future work; unresolved conflict blocks commit.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-006 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | SQLite conflict detection and commit-skip tests. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before conflict review UI exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 33 tests, including pending CCCD conflict creation, conflict commit-skip, and non-conflicting row commit.
- `scripts/bin/harness-cli story verify US-006` passed with `dotnet test ReserveForce.sln`.
