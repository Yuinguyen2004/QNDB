# US-052 CLI People Count Header

## Status

implemented

## Lane

normal

## Product Contract

The CLI `people` command prints how many personnel rows it is showing for non-empty output, so bounded previews are explicit.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- Non-empty `people` output includes `Hiển thị <n> hồ sơ.` before personnel rows.
- The count reflects shown rows after `--search` and `--limit`.
- Empty output keeps the existing `Không có hồ sơ phù hợp.` message.
- Full CCCD is never displayed.
- No UI, schema, import, backup, restore, pagination, or total-match query changes are included.

## Design Notes

- Reuse the existing `people.Count` from `PersonnelListQuery`.
- Do not add a total-match count; shown count is enough for this preview.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Focused CLI test for the count line with `--limit`. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required. |
| Platform | Not required. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- Focused CLI test covers `people --search alpha --limit 1` printing `Hiển thị 1 hồ sơ.`.
- `dotnet test ReserveForce.sln` passed: 82 tests.
- Harness story verify US-052 passed.
