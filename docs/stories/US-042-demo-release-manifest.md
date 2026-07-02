# US-042 Demo Release Manifest

## Status

implemented

## Lane

normal

## Product Contract

The demo package includes a small release manifest that identifies packaged app/CLI artifacts and the smoke commands expected for handoff.

## Acceptance Criteria

- `scripts/demo-package.sh` writes `manifest.txt` into `dist/qndb-showcase`.
- Manifest includes build timestamp, app artifact, CLI artifact, smoke commands, and expected integrity token `OK`.
- `docs/DEMO.md` mentions the manifest.
- Demo package still builds and packaged CLI backup listing still shows `OK`.

## Design Notes

- Text manifest is enough; no versioning or signing system.
- Non-goals: installer, CI release workflow, signed artifact.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-042 --unit 0 --integration 1 --e2e 1 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | Not needed. |
| Integration | `scripts/demo-package.sh` creates `manifest.txt`. |
| E2E | Packaged CLI `backup` then `backups`, assert output includes `OK`. |
| Platform | Not required. |
| Release | Not in scope. |

## Harness Delta

None planned.

## Evidence

- `scripts/demo-package.sh` now writes `manifest.txt` into `dist/qndb-showcase`.
- Manifest includes build timestamp, app/CLI artifacts, smoke commands, and expected backup integrity token `OK`.
- `docs/DEMO.md` mentions `manifest.txt`.
- `scripts/demo-package.sh` passed and `manifest.txt` content was checked.
- Packaged CLI smoke `backup` then `backups` passed and `backups` output contained `| OK`.
- `dotnet test ReserveForce.sln` passed: 71 tests.
