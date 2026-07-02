# US-046 Demo Package Personnel Preview Refresh

## Status

implemented

## Lane

normal

## Product Contract

The demo package instructions and manifest describe the current personnel preview/search workflow and include a packaged CLI `people` smoke command.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- `docs/DEMO.md` mentions the personnel list, selected read-only detail, and name/last-4 CCCD search.
- Packaged `README-demo.txt` mentions the same UI workflow.
- Package manifest includes the `people` smoke command.
- Packaged CLI smoke proves `people` prints masked CCCD output.
- No app behavior, schema, import, backup, or restore changes are included.

## Design Notes

- Keep this as docs/package script only.
- Reuse existing `scripts/demo-package.sh`.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Not required. |
| Integration | `scripts/demo-package.sh` creates updated README and manifest. |
| E2E | Packaged CLI import then `people`, assert masked CCCD output. |
| Platform | Not required. |
| Release | Demo package smoke. |

## Harness Delta

None planned.

## Evidence

- `scripts/demo-package.sh` passed.
- Generated `README-demo.txt` and `manifest.txt` include `people` smoke guidance.
- Packaged CLI import plus `people` smoke passed; output contained masked CCCD and no 12-digit CCCD pattern.
