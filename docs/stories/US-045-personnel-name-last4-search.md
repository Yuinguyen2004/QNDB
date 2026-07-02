# US-045 Personnel Name And Last-4 Search

## Status

implemented

## Lane

normal

## Product Contract

The Avalonia personnel preview can be filtered by full name text or the last four digits of CCCD. Search remains read-only and privacy-conscious.

## Relevant Product Docs

- `docs/product/official-excel-template.md`

## Acceptance Criteria

- A search box appears above the personnel list.
- Search matches full name case-insensitively.
- Search matches the last four CCCD digits.
- Results remain limited to 50 records and keep CCCD masked.
- No pagination, edit, delete, permissions, schema, CLI, import mapping, or backup/restore behavior changes are included.

## Design Notes

- Reuse `PersonnelListQuery`.
- Refresh the existing list when the search term changes.
- Keep selected detail in sync with visible results.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Focused ViewModel/query tests for name and last-4 search. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required. |
| Platform | Avalonia launch smoke. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- `dotnet test ReserveForce.sln` passed: 76 tests.
- Avalonia launch smoke stayed running until the 8-second timeout with no stderr.
