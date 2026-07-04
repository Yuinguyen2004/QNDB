# Validation

## Proof Strategy

Prove the local-only OCR path with deterministic synthetic files first. The story is not complete until OCR rows can be reviewed, edited, committed, and exported without bypassing existing safeguards.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Sidecar response JSON parsing; OCR candidate to draft row mapping; warning mapping for missing CCCD and low confidence. |
| Integration | Synthetic OCR response stages rows into the existing pending review flow; commit applies existing validation and conflict behavior. |
| E2E | Synthetic PDF/PNG/JPG input runs through local sidecar, review, edit, commit, and export. |
| Platform | Avalonia launch smoke; OCR missing dependency shows clear status and creates no pending batch. |
| Performance | One local file up to 20 pages or 200 rows does not block completion proof; larger files are rejected early. |
| Logs/Audit | OCR attempt does not leak full CCCD/passphrase; commit audit remains present through existing mutation flow. |

## Fixtures

- Synthetic PDF table with fake personnel rows.
- Synthetic PNG table with the same fake personnel rows.
- Synthetic JPG table with the same fake personnel rows.
- Error fixture or fake sidecar mode that returns `ok: false`.

## Commands

Add exact commands after implementation exists.

```text
dotnet test ReserveForce.sln --filter "FullyQualifiedName~OcrSidecarContractTests|FullyQualifiedName~OcrIntakeServiceTests|FullyQualifiedName~MainWindowViewModelTests|FullyQualifiedName~ShowcaseCliTests|FullyQualifiedName~OcrDemoFixtureTests"
dotnet test ReserveForce.sln
scripts/demo-package.sh
```

## Acceptance Evidence

- Focused tests passed: `dotnet test ReserveForce.sln --filter "FullyQualifiedName~OcrSidecarContractTests|FullyQualifiedName~OcrIntakeServiceTests|FullyQualifiedName~OcrDemoFixtureTests|FullyQualifiedName~MainWindowViewModelTests"` passed 37 tests.
- Full suite passed: `dotnet test ReserveForce.sln` passed 147 tests.
- Avalonia launch smoke ran for 10 seconds with no stderr until timeout.
- Sidecar smoke passed: `python3 tools/ocr-sidecar/ocr_sidecar.py smoke` processed synthetic PDF, PNG, and JPG with 2 rows each.
- Sidecar doctor passed with `.ocr-venv`, local VietOCR config/weights, local RAGFlow checkout, and DeepDoc ONNX models under `.ocr-backends`.
- Real non-manifest PDF smoke passed with `.ocr-venv/bin/python`: sidecar returned `status=ok`, `source_kind=pdf-scan`, 1 page, 2 draft rows, second-row CCCD, birth/rank/phone extraction, and no errors.
- Remaining customer-risk evidence: run against customer sample scans when available and tune layout/handwriting heuristics for those forms.
