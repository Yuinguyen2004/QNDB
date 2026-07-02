# US-051 Demo Package CLI Limit Refresh

## Status

implemented

## Lane

normal

## Product Contract

The demo package instructions and manifest describe CLI `people --limit` and include a packaged smoke command for the bounded personnel preview.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- `docs/DEMO.md` includes `people --limit`.
- Packaged `README-demo.txt` includes `people --limit`.
- Package manifest includes the `people --limit` smoke command.
- Packaged CLI smoke proves `people --search 1797 --limit 1` prints masked personnel output.
- No CLI behavior, UI, schema, import, backup, restore, or pagination changes are included.

## Design Notes

- Update existing package generation text in `scripts/demo-package.sh`.
- Reuse the existing demo package build and smoke pattern.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Not required for docs/package text refresh. |
| Integration | `scripts/demo-package.sh` creates updated README and manifest. |
| E2E | Packaged CLI `people --limit 1`, assert masked output. |
| Platform | Not required. |
| Release | Not required. |

## Harness Delta

None planned.

## Evidence

- Generated `README-demo.txt` and `manifest.txt` include `people --limit 1`.
- `scripts/demo-package.sh` passed.
- Packaged CLI `people --search 1797 --limit 1` smoke printed masked CCCD output and no 12-digit CCCD pattern.
- Harness story verify US-051 passed.
