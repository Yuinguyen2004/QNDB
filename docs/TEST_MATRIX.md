# Test Matrix

[PROJECT_STATUS.md](PROJECT_STATUS.md) is the concise snapshot;
`scripts/bin/harness-cli query matrix` is the durable per-story authority.

| Scope | Stories | Status | Durable proof |
| --- | ---: | --- | --- |
| Implemented story records | 73 | implemented | Verified 2026-07-13: `dotnet test ReserveForce.sln` passed 137/137 |
| OCR core pilot foundation | US-075 | planned | preflight code and synthetic/fail-closed checks exist; governed proof is pending |

The product proof includes official/legacy Excel review and commit, personnel
CRUD with soft delete/restore, encrypted SQLite, backup/hash/preflight/restore,
official-template export, fake workbook, and the Windows self-contained package.

## Queries

```bash
dotnet test ReserveForce.sln
scripts/bin/harness-cli query matrix
scripts/bin/harness-cli story verify US-075
```

Do not treat a story verification result as governed OCR completion. See
`docs/stories/US-075-ocr-core-pilot-dataset-foundation/validation.md` for the
remaining evidence gates.
