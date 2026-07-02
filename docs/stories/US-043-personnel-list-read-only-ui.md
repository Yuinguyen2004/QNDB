# US-043 Personnel List Read-Only UI

## Status

implemented

## Lane

normal

## Product Contract

The app shows a read-only, privacy-conscious preview of imported personnel. The preview is limited to the first 50 records and exposes only full name, masked CCCD, and created date.

## Relevant Product Docs

- `docs/product/official-excel-template.md`

## Acceptance Criteria

- Avalonia shows the first 50 imported personnel records.
- CLI `people` shows the same limited fields.
- CCCD is masked to the last four digits only.
- No create, edit, delete, filtering, search, pagination, permissions, AI/reporting, import mapping, or backup/restore behavior changes are included.

## Design Notes

- Queries: read `quan_nhan` ordered by `CreatedAt`, limited to 50.
- Domain rules: full CCCD must not be displayed.
- UI surfaces: existing main window only.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Focused query/masking behavior through UI/CLI tests. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | CLI `people` command output test. |
| Platform | Not required for this narrow read-only list. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- `dotnet test ReserveForce.sln` passed: 73 tests.
- Avalonia launch smoke stayed running until the 8-second timeout with no stderr.
