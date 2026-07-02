# US-049 Demo Package CLI Search Refresh

## Status

implemented

## Lane

normal

## Product Contract

The demo package instructions and manifest describe CLI `people --search` and the empty-result message.

## Relevant Product Docs

- `docs/DEMO.md`

## Acceptance Criteria

- `docs/DEMO.md` includes `people --search`.
- Packaged `README-demo.txt` includes `people --search`.
- Package manifest includes the `people --search` smoke command.
- Docs mention `Không có hồ sơ phù hợp.` for empty CLI results.
- Packaged CLI smoke proves `people --search missing` prints the empty message.
- No app behavior, schema, import, backup, or restore changes are included.

## Design Notes

- Keep this as docs/package script only.
- Reuse `scripts/demo-package.sh`.

## Validation

| Layer | Expected proof |
| --- | --- |
| Unit | Not required. |
| Integration | `scripts/demo-package.sh` creates updated README and manifest. |
| E2E | Packaged CLI `people --search missing`, assert empty message. |
| Platform | Not required. |
| Release | Demo package smoke. |

## Harness Delta

None planned.

## Evidence

- `scripts/demo-package.sh` passed.
- Generated `README-demo.txt` and `manifest.txt` include `people --search missing`.
- Packaged CLI `people --search missing` smoke printed `Không có hồ sơ phù hợp.`.
