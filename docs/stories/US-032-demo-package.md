# US-032 Demo Package

## Status

implemented

## Lane

normal

## Product Contract

The MVP can be published into a local demo folder with clear instructions for a customer-facing walkthrough.

## Relevant Product Docs

- `docs/DEMO.md`
- `docs/stories/US-031-minimal-avalonia-showcase-ui.md`

## Acceptance Criteria

- A script publishes the Avalonia app into `dist/qndb-showcase`.
- The package includes a short demo README.
- Generated local data is ignored by git.
- Existing tests remain green.

## Evidence

- Added `scripts/demo-package.sh`.
- Added `docs/DEMO.md`.
- Added generated local `data/` to `.gitignore`.
- `scripts/demo-package.sh` passed and published `dist/qndb-showcase`.
- `dotnet test ReserveForce.sln --no-build` passed: 63 tests.
