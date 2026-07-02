# US-048 Personnel Empty State Polish

## Status

implemented

## Lane

normal

## Product Contract

Personnel preview surfaces show a clear empty message when no records exist or a search returns no matches.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- Avalonia shows an empty message when there are no personnel records.
- Avalonia shows the same empty message when search returns no matches.
- CLI `people` prints `Không có hồ sơ phù hợp.` after the header when empty.
- No schema, import, backup, restore, pagination, edit, or package behavior changes are included.

## Design Notes

- Reuse existing `People` collection and `PersonnelListQuery`.
- Keep output privacy-conscious.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Focused ViewModel and CLI tests. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required. |
| Platform | Avalonia launch smoke. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- `dotnet test ReserveForce.sln` passed: 80 tests.
- Avalonia launch smoke stayed running until the 8-second timeout with no stderr.
