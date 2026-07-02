# US-050 CLI People Limit

## Status

implemented

## Lane

normal

## Product Contract

The CLI `people` command accepts `--limit <n>` to show a smaller bounded read-only personnel preview while keeping the default cap at 50.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- `people` without `--limit` still shows at most 50 records.
- `people --limit <n>` returns at most `n` records for values from 1 through 50.
- `people --limit <n>` still works with `--search`.
- Invalid limits return exit code 2 with a clear error.
- Full CCCD is never displayed.
- No UI, schema, import, backup, restore, pagination, or package behavior changes are included.

## Design Notes

- Reuse `PersonnelListQuery`.
- Keep existing `people` output shape.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Focused CLI tests for valid and invalid limits. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required. |
| Platform | Not required. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- Focused CLI tests cover `people --search alpha --limit 1` and invalid `--limit 51`.
- `dotnet test ReserveForce.sln` passed: 82 tests.
- Harness story verify US-050 passed.
