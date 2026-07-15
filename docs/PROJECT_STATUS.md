# Project Status

Updated from the current verified repository state on 2026-07-13. This is the
canonical concise status source; story packets retain detailed evidence.

## Delivered desktop product

- .NET 8 desktop app (Avalonia 12.0.5) and CLI.
- EF Core SQLite.Core with SQLCipher; schema version 3 and seven mapped tables.
- ClosedXML official-template handling: official and legacy Excel review/commit,
  conflict/quality review, and official-template export.
- Personnel CRUD, soft delete/restore, audit, backup/hash/preflight/restore,
  deterministic fake workbook, and self-contained Windows `win-x64` package.

## Delivery and proof snapshot

- 74 stories total: 73 implemented; US-075 is planned.
- Verified 2026-07-13: `dotnet test ReserveForce.sln` passed 137/137.
- Current detailed story state: `scripts/bin/harness-cli query matrix`.
- The Windows pilot package is self-contained `win-x64`; no Linux or OCR
  product bundle is currently released.

## OCR boundary and active gate

OCR remains a separate Python lab (`tools/ocr-paddle`), with no desktop/CLI
product path and no automatic personnel write. The current exact CCCD result is
0 matches across 16 verified labels. It is not a product OCR capability claim.

US-075 has implemented encrypted-workspace destination preflight plus a shared
controlled-original preflight for approved read-only PDF/XLSX roots, type and
symlink checks, canonical SHA-256 inventory, and before/after no-change proof.
The synthetic candidate flow now also requires a private reconciliation ledger,
applies workbook-versus-ledger CCCD precedence, and binds canonical source-
inventory/workbook/ledger/algorithm values so stale splits and reviews fail.
All current evidence is synthetic/fail-closed. Real Ubuntu LUKS and Windows
BitLocker success proof, Windows private-permission proof, governed source-store
approval/ACL proof, authenticated coordinator approval/seal binding, and all
governed-data gates remain pending. No governed data run has occurred.

Current private intake evidence is still insufficient: the official workbook
has 299 unique STTs and 156 valid CCCDs, while the local map has 20 included
units, one A3 exclusion, and 16 unresolved scan/workbook conflicts. Completion
requires at least 220 eligible real groups before sealing exactly 200 as
120 train, 30 dev, and 50 holdout, plus the required 50/24/6 secondary review.

## Known tooling gap

The OCR virtual environment currently lacks `openpyxl`; the review self-test
passes with system Python and `openpyxl` 3.1.5. Align the environment before
claiming the documented OCR setup is fully reproducible.

## Next work

1. Obtain positive Ubuntu LUKS and Windows BitLocker/private-permission proof,
   plus governed approved-path/read-only ACL evidence for original sources.
2. Reconcile the 16 conflicts into the private ledger with real out-of-band
   approvals and bind the resulting digests into the approved dataset seal.
3. Acquire at least 220 eligible groups and complete required review before
   model training, holdout, or
   app integration.

Do not infer completion from synthetic checks or `story verify US-075`.
