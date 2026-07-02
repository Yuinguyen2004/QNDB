# US-030 Minimal Customer Showcase MVP

## Status

implemented

## Lane

normal

## Product Contract

The project has a runnable MVP surface that can demonstrate the implemented official-template import, SQLite persistence, backup metadata, and audit summary without requiring a developer to call test code directly.

## Relevant Product Docs

- `docs/product/official-excel-template.md`
- `SPEC_v0.3.md`

## Acceptance Criteria

- A command can import the official Excel workbook into a file-backed SQLite database.
- The command prints Vietnamese summary counts for imported, skipped, warning, error, conflict, backup, and audit state.
- A command can show current MVP status from the same SQLite database.
- A command can list backup metadata.
- The existing test suite remains green and a smoke command proves the MVP surface runs.

## Design Notes

- Commands: `ReserveForce.Cli import`, `status`, `backups`.
- Queries: aggregate counts only; no personnel data is printed because the source workbook contains personnel-like data.
- Tables: reuses existing import, backup, audit, and personnel tables.
- UI surfaces: console MVP now; desktop UI remains a later story.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-030 --unit 1 --integration 1 --e2e 1 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | Existing service tests stay green. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | `dotnet run --project src/ReserveForce.Cli -- import ...` then `status`/`backups`. |
| Platform | Not required for console MVP. |
| Release | Not required. |

## Harness Delta

No harness change expected.

## Evidence

- Added `src/ReserveForce.Cli` with `import`, `status`, and `backups` commands.
- `dotnet build ReserveForce.sln` passed.
- `dotnet test ReserveForce.sln --no-build` passed: 60 tests.
- Smoke import command passed against `QNDB_đợt_2_final.xlsx`: 897 staged rows, 285 created personnel, 14 skipped rows, 429 warnings, 14 errors, 0 conflicts, 1 backup, 2 audit rows.
- Smoke `status` command printed the persisted MVP summary.
- Smoke `backups` command listed the generated `BEFORE_IMPORT` backup metadata.
