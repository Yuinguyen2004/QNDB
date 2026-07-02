# US-044 Personnel Detail Read-Only View

## Status

implemented

## Lane

normal

## Product Contract

The Avalonia app shows a read-only detail panel for the selected imported personnel record. Detail fields remain privacy-conscious and display only full name, masked CCCD, and created date.

## Relevant Product Docs

- `docs/product/official-excel-template.md`

## Acceptance Criteria

- Selecting a person in the personnel list updates the detail panel.
- The detail panel shows full name, masked CCCD, and created date.
- Full CCCD is never displayed.
- No create, edit, delete, search, filtering, pagination, permissions, CLI, import mapping, or backup/restore behavior changes are included.

## Design Notes

- Reuse the US-043 personnel preview item.
- Keep selection state in `MainWindowViewModel`.
- No schema or query change is required.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Focused ViewModel selection test. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required. |
| Platform | Avalonia launch smoke. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- `dotnet test ReserveForce.sln` passed: 74 tests.
- Avalonia launch smoke stayed running until the 8-second timeout with no stderr.
