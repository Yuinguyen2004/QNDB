# Validation

## Proof Strategy

Prove all 21 CCCD rows are reviewed and classified locally, exact-match uses
only verified 12-digit labels, output is aggregate-only, and tracked files
contain no real identifiers.

## Test Plan

| Layer | Cases |
| --- | --- |
| Unit | Label normalization, blank-label fallback, exact/non-exact rows |
| Integration | Prepared run label coverage and numeric-tuned/ensemble summaries |
| E2E | Not applicable; benchmark-only tooling |
| Platform | Local Python/PaddleOCR execution |
| Performance | Record benchmark runtime only |
| Logs/Audit | No raw CCCD, name, filename, or OCR text in terminal/tracked evidence |

## Fixtures

- Synthetic self-test rows only in tracked code.
- Ignored prepared run `tools/ocr-paddle/data/prep/20260708-170558`.

## Commands

```text
python3 -m py_compile tools/ocr-paddle/baseline_recognize.py
.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --self-test
.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --run tools/ocr-paddle/data/prep/20260708-170558 --numeric-tuned
.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --run tools/ocr-paddle/data/prep/20260708-170558 --numeric-ensemble
git diff --check
```

## Acceptance Evidence

- Reviewed all 21 CCCD targets: 16 verified 12-digit labels, 3 genuinely blank
  fields, 1 ambiguous handwritten value left unlabeled, and 1 non-page-1 A3
  side excluded.
- The original manifest was backed up byte-for-byte before an atomic update;
  exactly 16 label cells changed and all non-CCCD labels stayed blank.
- Numeric-tuned exact-match: `0/16`; its shape metric remains `6/21`.
- Numeric-ensemble exact-match: `0/16`; its shape metric remains `7/21`.
- Both prediction files contain 378 unique composite keys, cover all 16 labeled
  keys, and contain no label column.
- `py_compile`, synthetic self-test, numeric-tuned and numeric-ensemble local
  runs, ignore checks, aggregate privacy checks, and `git diff --check` passed.
- Harness security-scan and performance-benchmark capabilities are inactive;
  a bounded independent privacy review found no label leakage or metric issue.
- The review's one low manifest path-containment finding was fixed with a
  shared resolve-within guard for primary and fallback image reads; self-test
  and the full numeric-ensemble run passed after the fix.
