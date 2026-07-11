# Lightweight OCR Lab

Local lab for the next OCR attempt. This stays outside the product app until
quality and laptop performance are proven.

## Setup

```bash
tools/ocr-paddle/setup.sh
```

The setup creates `.ocr-paddle-venv`, installs PaddleOCR CPU dependencies,
downloads `latin_PP-OCRv5_mobile_rec` into `tools/ocr-paddle/models/`, and runs
a recognition-only smoke image.

## Dataset Shape

When the customer PDFs arrive, convert them to cropped field images and label
files:

```bash
.ocr-paddle-venv/bin/python tools/ocr-paddle/prepare_dataset.py --limit 20
```

The script reads PDFs from `data/training/` by default and writes ignored local
outputs under `tools/ocr-paddle/data/prep/<run-id>/`:

- `pages/`: normalized rendered page images.
- `crops/`: field crops grouped by field name.
- `review_manifest.csv`: crop review rows with blank labels.
- `source_index.local.csv`: local doc id to source path mapping.
- `contact_sheet.jpg`: quick visual crop QA.

```text
relative/path/to/crop.png<TAB>expected text
```

Keep raw customer data under `tools/ocr-paddle/data/`; it is ignored by git.
Do not commit generated crops, contact sheets, source indexes, or labels.

Run the local recognition baseline over the latest prepared run:

```bash
.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py
```

Run the numeric-tuned profile for date/CCCD crops:

```bash
.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --numeric-tuned
```

Run the date-line fallback profile when numeric fields need the stronger local
benchmark:

```bash
.ocr-paddle-venv/bin/python tools/ocr-paddle/baseline_recognize.py --numeric-ensemble
```

It writes `paddle_baseline_predictions.local.csv` and
`paddle_baseline_summary.csv` into the ignored run folder. With
`--numeric-tuned`, it writes `paddle_numeric_tuned_predictions.local.csv` and
`paddle_numeric_tuned_summary.csv`. With `--numeric-ensemble`, it writes
`paddle_numeric_ensemble_predictions.local.csv` and
`paddle_numeric_ensemble_summary.csv`. The terminal output contains aggregate
counts and scores only.

The numeric-tuned profile currently uses separate lightweight mobile recognizer
settings for day, month, year, and CCCD. It is benchmark tooling, not app
integration.

The numeric-ensemble profile adds date-line fallbacks for birth fields and a
shifted CCCD crop when the tuned crop does not yield 12 digits. It reuses the
same local recognizer and remains benchmark tooling, not app integration.

For CCCD exact-match, fill the `label` cell on `citizen_id` rows in
`review_manifest.csv` with exactly 12 ASCII digits. The summary joins manifest
labels to predictions by `doc_id`, `page`, `side`, `field`, and `crop_path`,
then compares the label with normalized prediction text. It reports aggregate
`labeled`, `exact_matches`, `exact_mismatches`, `invalid_labels`, and
`exact_match_accuracy` counts only. Blank labels are ignored, invalid labels do
not enter the accuracy denominator, and accuracy is `n/a` when no valid labels
exist. Labels are never copied to the predictions CSV or terminal output.

## Scope

- Baseline: PaddleOCR PP-OCRv5 mobile recognition.
- First target: Vietnamese Latin text and numeric fields.
- Dataset prep currently targets page 1 fixed fields only; add page 2 boxes
  after page 1 crop quality is proven.
- Long fields use wider recognition input (`3x48x960`) to avoid over-compressing
  names plus CCCD numbers.
- Skip app integration until OCR reaches acceptable review metrics.
- Skip full-page VLM OCR for customer laptops.
