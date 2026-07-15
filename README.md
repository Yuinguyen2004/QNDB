# QNDB Management

Offline Vietnamese desktop pilot for reserve-force personnel management and
official Excel-template workflows.

Current verified product status is maintained in
[docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md). It is the authority for
implemented scope, validation, known gaps, and next work.

## Run and verify

```bash
dotnet test ReserveForce.sln
scripts/bin/harness-cli query matrix
scripts/demo-package.sh
```

The product is .NET 8 with an Avalonia desktop app and CLI. See
[docs/DEMO.md](docs/DEMO.md) for the Windows pilot package and
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for component boundaries.

OCR remains an isolated lab and is not part of the app or pilot package.
