# US-041 Demo Package Integrity Smoke

## Status

implemented

## Lane

normal

## Product Contract

The demo package instructions show how to prove packaged CLI backup listing includes integrity output.

## Acceptance Criteria

- `docs/DEMO.md` tells the operator to expect `OK` from CLI `backups`.
- Packaged `README-demo.txt` tells the operator to expect `OK` and explains `HASH_MISMATCH`.
- Packaged CLI smoke proves `backups` output contains `OK`.
- Demo package still builds.

## Design Notes

- Docs only plus smoke proof.
- Non-goals: backup repair, filters, UI changes.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-041 --unit 0 --integration 1 --e2e 1 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | Not needed. |
| Integration | `scripts/demo-package.sh`. |
| E2E | Packaged CLI `backup` then `backups`, assert output includes `OK`. |
| Platform | Not required. |
| Release | Not in scope. |

## Harness Delta

None planned.

## Evidence

- `docs/DEMO.md` now says valid `backups` rows end with `OK` and `HASH_MISMATCH` means the file no longer matches its stored hash.
- Packaged `README-demo.txt` includes the same integrity guidance.
- `scripts/demo-package.sh` passed.
- Packaged CLI smoke `backup` then `backups` passed and `backups` output contained `| OK`.
- `dotnet test ReserveForce.sln` passed: 71 tests.
