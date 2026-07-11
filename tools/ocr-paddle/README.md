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

## Ground-truth review benchmark

`review_benchmark.py` keeps candidate values, approved labels, and review
workbooks local and ignored. It never edits the official workbook. Use an
explicit local `stt_map.local.csv`
(`doc_id,page,side,stt,disposition`), where every manifest page/side is either
`INCLUDE` or reviewed `EXCLUDE_LAYOUT`, plus a private ignored local root:

```bash
python tools/ocr-paddle/review_benchmark.py preview-xlsx --local-root <ignored-local-root> --run <prep-run> --stt-map <stt_map.local.csv> --official-xlsx <official.xlsx> --source-root <pdf-root> --predictions <predictions.local.csv> --out <preview.local.xlsx> --ignored-out <preview-ignored.local.csv>
python tools/ocr-paddle/review_benchmark.py candidates --local-root <ignored-local-root> --run <prep-run> --stt-map <stt_map.local.csv> --official-xlsx <official.xlsx> --source-root <pdf-root> --predictions <predictions.local.csv> --out <candidates.local.csv> --ignored-out <ignored.local.csv>
python tools/ocr-paddle/review_benchmark.py seal-split --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --out <split.local.csv>
python tools/ocr-paddle/review_benchmark.py review-xlsx --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --partition train --out <train-review.local.xlsx>
python tools/ocr-paddle/review_benchmark.py review-xlsx --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --partition dev --out <dev-review.local.xlsx>
python tools/ocr-paddle/review_benchmark.py review-xlsx --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --partition holdout --out <holdout-review.local.xlsx>
python tools/ocr-paddle/review_benchmark.py evaluate --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --review-xlsx <holdout-review.local.xlsx> --out <metrics.local.csv>
```

Candidates use the read-only sheet-1 CCCD/date/name cells as local reference
labels, prefilled for human confirmation only. Every mutable input and output
must be inside `--local-root`; that directory is mode `0700`, and generated
files are mode `0600`. Source PDFs remain read-only external inputs. The
official workbook may also remain external, but a copy inside the repository
must be ignored; it is opened read-only and hash-checked before and after use.
Sealing selects an eligible
candidate cohort of exactly 200 person groups with valid CCCD references and
allocates 120/30/50 train/dev/holdout groups; it is not a claim of 200
human-verified labels. Existing valid manifest CCCD labels are train-only.
Review workbooks are partition-specific; holdout confirmation requires two
different reviewers. The preview command is intentionally non-evaluable. The
terminal and metrics CSV contain aggregate-only results. Run the synthetic-only
check with:

Reviewer names are self-declared audit metadata, not authenticated identities.
Confirm distinct-human review out of band with explicit user approval.

```bash
python tools/ocr-paddle/review_benchmark.py --self-test
```

For train-only pinning, fill a manifest `citizen_id` `label` with exactly 12
ASCII digits. It is never printed; review confirmation remains mandatory for
metrics. If a prior verified label and a valid official-workbook CCCD disagree,
candidate generation fails closed and requires manual STT/truth resolution.

## Scope

- Baseline: PaddleOCR PP-OCRv5 mobile recognition.
- First target: Vietnamese Latin text and numeric fields.
- Dataset prep currently targets page 1 fixed fields only; add page 2 boxes
  after page 1 crop quality is proven.
- Long fields use wider recognition input (`3x48x960`) to avoid over-compressing
  names plus CCCD numbers.
- Skip app integration until OCR reaches acceptable review metrics.
- Skip full-page VLM OCR for customer laptops.
