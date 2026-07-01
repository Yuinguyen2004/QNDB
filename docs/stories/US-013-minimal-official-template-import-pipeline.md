# US-013 Minimal Official Template Import Pipeline

## Status

implemented

## Lane

normal

## Product Contract

The app can run the current minimal official-template import steps through one helper without adding new workflow behavior.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `DB_SCHEMA_v0.2.md`
- `docs/product/official-excel-template.md`

## Acceptance Criteria

- Pipeline stages official workbook rows.
- Pipeline runs staged quality scan and CCCD conflict detection.
- Pipeline runs minimal commit and marks the batch `IMPORTED`.
- Pipeline refreshes batch summary counts after commit.
- Pipeline writes personnel only through existing minimal commit behavior.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: batch status, staged row counts, row outcomes, summary counts, and personnel counts.
- API: `OfficialTemplateImportPipeline`.
- Tables: existing import and personnel tables.
- Domain rules: this is orchestration only; no new validation, conflict policy, UI, backup, audit, or transaction boundary.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-013 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | None beyond existing helpers. |
| Integration | SQLite full minimal pipeline test against official workbook. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before UI workflow exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 46 tests.
- `scripts/bin/harness-cli story verify US-013` passed with `dotnet test ReserveForce.sln`.
