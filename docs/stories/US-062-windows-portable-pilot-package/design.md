# Design

## Domain Model

No product schema change. The package is a distributable folder.

## Application Flow

1. `scripts/demo-package.sh` publishes `ReserveForce.App` and `ReserveForce.Cli` for `win-x64`.
2. The script copies or generates `training/qndb-pilot-fake.xlsx`.
3. The script writes `README-pilot.txt` and `manifest.txt`.
4. Smoke commands in the manifest use the fake workbook and aggregate/masked outputs.

## Interface Contract

```text
scripts/demo-package.sh
```

Optional environment:

- `RUNTIME`, default `win-x64`.
- `SELF_CONTAINED`, default `true`.

## Data Model

No schema change.

## UI / Platform Impact

Package output path changes to `dist/qndb-pilot-win-x64`.

## Observability

Manifest records build time, runtime, artifacts, smoke commands, and expected privacy tokens.

## Alternatives Considered

1. MSI installer: rejected for pilot handoff because a folder package is the smallest working deliverable.
2. Framework-dependent by default: rejected because the pilot handoff should run without asking the unit to install .NET first. `SELF_CONTAINED=false` remains available for smaller internal builds.
