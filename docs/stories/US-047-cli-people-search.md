# US-047 CLI People Search

## Status

implemented

## Lane

normal

## Product Contract

The CLI `people` command can filter the read-only personnel preview by full name text or the last four CCCD digits while keeping output privacy-conscious.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- `people --search <text>` filters by full name case-insensitively.
- `people --search <digits>` filters by matching CCCD suffix.
- Output remains capped at 50 records.
- Full CCCD is never displayed.
- No UI, schema, import, backup, restore, pagination, or edit behavior changes are included.

## Design Notes

- Reuse `PersonnelListQuery`.
- Keep existing `people` output shape.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Focused CLI test for search and masking. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required. |
| Platform | Not required. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- `dotnet test ReserveForce.sln` passed: 77 tests.
