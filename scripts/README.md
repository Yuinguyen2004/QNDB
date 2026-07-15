# Scripts

## Local Harness

`scripts/bin/harness-cli` is the local Harness CLI; `scripts/schema/` contains
its versioned SQLite migrations. Use it for Harness state, for example:

```bash
scripts/bin/harness-cli query matrix
scripts/bin/harness-cli query backlog
scripts/bin/harness-cli story verify <story-id>
scripts/bin/harness-cli audit
```

## Pilot Package

`scripts/demo-package.sh` publishes the current `win-x64` QNDB pilot package
under `dist/qndb-pilot-win-x64`. It uses the fake pilot workbook when available
and must not package the official workbook.

```bash
scripts/demo-package.sh
```

## Validation

```bash
dotnet test ReserveForce.sln
python3 -m py_compile tools/ocr-paddle/workspace_preflight.py tools/ocr-paddle/review_benchmark.py tools/ocr-paddle/prepare_dataset.py tools/ocr-paddle/baseline_recognize.py
python3 tools/ocr-paddle/workspace_preflight.py
python3 tools/ocr-paddle/review_benchmark.py --self-test
python3 tools/ocr-paddle/prepare_dataset.py --self-test
scripts/bin/harness-cli story verify <story-id>
```

OCR checks are synthetic/development checks and do not authorize governed OCR
data processing.
