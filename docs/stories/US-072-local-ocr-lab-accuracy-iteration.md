# US-072 Local OCR Lab Accuracy Iteration

## Status

implemented

## Lane

normal

## Product Contract

Local OCR lab tooling must produce aggregate accuracy evidence above 50% on the
current local OCR dataset before any real app run is reconsidered. Raw training
filenames, CCCD, and field values stay local-only.

This is historical benchmark-only acceptance for US-072, not the current
governed dataset, holdout, or release-quality gate defined by US-075.

## Relevant Product Docs

- `tools/ocr-paddle/README.md`
- `tasks/todo.md`

## Acceptance Criteria

- Current OCR lab failures are measured with aggregate-only output.
- The smallest benchmark-only change improves at least one target metric above
  50% on the current local dataset.
- Local prediction text remains ignored and is not pasted into docs or terminal
  summaries.

## Design Notes

- Commands: `tools/ocr-paddle/prepare_dataset.py`,
  `tools/ocr-paddle/baseline_recognize.py`.
- Domain rules: benchmark-only; no product app OCR re-entry.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id <id> --unit 1 --integration 1 --e2e 0 --platform 1`.

| Layer | Expected proof |
| --- | --- |
| Unit | `python3 -m py_compile tools/ocr-paddle/baseline_recognize.py tools/ocr-paddle/prepare_dataset.py` |
| Integration | Local OCR benchmark run on prepared crops with aggregate-only summary |
| E2E | Not required; OCR remains outside the app |
| Platform | `git diff --check` |
| Release | Not required |

## Harness Delta

None planned.

## Evidence

- Intake recorded as `#99`; durable story recorded as `US-072`.
- Current numeric-tuned aggregate on prepared run `20260708-170558`:
  `birth_day 12/21`, `birth_month 7/21`, `birth_year 3/21`,
  `citizen_id 6/21`, total `28/84`.
- New numeric-ensemble aggregate on the same prepared run:
  `birth_day 19/21`, `birth_month 16/21`, `birth_year 13/21`,
  `citizen_id 6/21`, total `54/84`.
- Proof commands passed:
  `python3 -m py_compile tools/ocr-paddle/baseline_recognize.py tools/ocr-paddle/prepare_dataset.py`;
  `.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --self-test`;
  `.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --run tools/ocr-paddle/data/prep/20260708-170558 --numeric-tuned`;
  `.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --run tools/ocr-paddle/data/prep/20260708-170558 --numeric-ensemble`;
  `git diff --check`.
- Raw prediction text and generated fallback crops remain local-only under
  ignored `tools/ocr-paddle/data/`.
