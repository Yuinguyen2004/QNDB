# US-073 Local OCR CCCD Recovery

## Status

implemented

## Lane

normal

## Product Contract

The local OCR lab must improve CCCD recognition beyond the historical `6/21`
valid-shape baseline on the prepared benchmark run without exposing source
filenames or field values. OCR remains benchmark-only and does not re-enter the
product app.

## Relevant Product Docs

- `tools/ocr-paddle/README.md`
- `tasks/todo.md`

## Acceptance Criteria

- CCCD failure analysis prints aggregate counts only.
- Exact-match is used when compatible local labels exist; otherwise the result
  is explicitly described as valid-shape coverage rather than accuracy.
- The smallest crop, preprocessing, or already-installed recognition variant
  that improves the CCCD metric is retained.
- Raw predictions, generated crops, filenames, and CCCD values remain in
  ignored local files.

## Design Notes

- Commands: `tools/ocr-paddle/baseline_recognize.py`.
- Domain rules: benchmark-only; no product app OCR re-entry and no Hub upload.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id <id> --unit 1 --integration 1 --e2e 0 --platform 1`.

| Layer | Expected proof |
| --- | --- |
| Unit | `python3 -m py_compile tools/ocr-paddle/baseline_recognize.py tools/ocr-paddle/prepare_dataset.py` and `baseline_recognize.py --self-test` |
| Integration | Local CCCD benchmark on prepared run `20260708-170558` with aggregate-only output |
| E2E | Not required; OCR remains outside the app |
| Platform | `git diff --check` |
| Release | Not required |

## Harness Delta

None planned.

## Evidence

- Intake recorded as `#100`; durable story recorded as `US-073`.
- Starting point: numeric-tuned and numeric-ensemble both report CCCD
  valid-shape coverage `6/21` on prepared run `20260708-170558`.
- The prepared manifest has `0/21` CCCD labels, so the final result is
  valid-shape coverage only; no exact-match accuracy claim is made.
- Bounded native-aspect, blue-mask, and shifted-box trials each added the same
  one stable key, and their combined CCCD coverage remained `7/21`.
- Retained only shifted box `(0.145, 0.288, 0.410, 0.335)`, reusing
  `en_PP-OCRv5_mobile_rec` at width `320` and the existing recognizer cache.
- Numeric-tuned remains `28/84` with CCCD `6/21`. Numeric-ensemble reached
  `55/84` (65.5%) with CCCD `7/21`, 378 rows, zero errors, and CCCD attempts
  split as current `20` and shifted `1`.
- Validation passed: `py_compile`, `baseline_recognize.py --self-test`, the
  numeric-tuned and numeric-ensemble benchmarks, and `git diff --check`.
- OCR remains benchmark-only; no product app integration was added.
