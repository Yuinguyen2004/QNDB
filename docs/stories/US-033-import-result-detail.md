# US-033 Import Result Detail

## Status

implemented

## Lane

normal

## Product Contract

The showcase UI displays aggregate import quality results so reviewers can see why rows were skipped without exposing row-level personal data.

## Relevant Product Docs

- `SPEC_v0.3.md`
- `docs/product/official-excel-template.md`
- `docs/stories/US-031-minimal-avalonia-showcase-ui.md`

## Acceptance Criteria

- The UI shows aggregate counts grouped by issue code.
- Vietnamese labels are used for known issue codes.
- Row-level personnel data is not shown.
- A focused test covers the aggregate summary.

## Evidence

- Added `IssueSummary` to the Avalonia view model.
- UI shows Vietnamese aggregate labels for `MISSING_CCCD`, `INVALID_CCCD`, `DUPLICATE_CCCD`, and `MISSING_FULL_NAME`.
- Summary is scoped to the latest import batch.
- Added focused tests for aggregate issue summary.
- `dotnet test ReserveForce.sln --no-build` passed: 63 tests.
