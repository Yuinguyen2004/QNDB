# US-039 Restore Audit Status

## Status

implemented

## Lane

normal

## Product Contract

The Avalonia dashboard and CLI status show the latest completed restore audit as aggregate status without exposing row-level personnel data.

## Acceptance Criteria

- UI refresh shows a default message when no restore audit exists.
- UI refresh shows the latest `RESTORE_COMPLETED` audit summary when present.
- CLI `status` prints the latest restore summary when present.
- Focused tests cover UI and CLI status output.

## Design Notes

- Query: newest `AuditLog` where `Action == "RESTORE_COMPLETED"`.
- UI: add one text line in the existing aggregate status panel.
- CLI: add one optional line in existing `status`.
- Non-goals: audit log viewer, filters, user identity, schema changes.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-039 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | ViewModel and CLI tests for latest restore status. |
| Integration | `dotnet test ReserveForce.sln`. |
| E2E | Not required; no new workflow. |
| Platform | Not required. |
| Release | Not in scope. |

## Harness Delta

None planned.

## Evidence

- Added `LatestRestore` aggregate status to the Avalonia ViewModel and dashboard.
- Added latest restore audit line to CLI `status`.
- Added focused ViewModel and CLI tests for latest restore status.
- `dotnet test ReserveForce.sln` passed: 70 tests.
