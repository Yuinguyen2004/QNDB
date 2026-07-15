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

Authoritative customer PDFs may remain in existing controlled read-only storage
outside the project and should be referenced by an explicitly approved source
path. If a PDF, workbook, or other copy is placed under
`tools/ocr-paddle/data/` or another project-controlled workspace, it becomes a
mutable workspace artifact: BitLocker/LUKS destination preflight is mandatory
before copying or writing, and no unencrypted temporary file or copy may be
created.

After an approved encrypted workspace root exists and the preflight passes,
convert PDFs to cropped field images and label files:

```bash
.ocr-paddle-venv/bin/python tools/ocr-paddle/prepare_dataset.py --input <approved-read-only-pdf-root> --out <encrypted-workspace-root> --limit 20
```

The source root and every selected PDF must already be read-only to the running
identity, contain no symlink, and pass PDF signature checks. The script records
a canonical SHA-256 inventory in memory and verifies the complete selected
inventory again before publishing the private run. It writes only under the
approved encrypted output root:

The command-line roots select paths; they do not approve them. The data
coordinator must bind those exact roots to the governed run out of band before
real use.

- `pages/`: normalized rendered page images.
- `crops/`: field crops grouped by field name.
- `review_manifest.csv`: crop review rows with blank labels.
- `source_index.local.csv`: local doc id to source path mapping.
- `contact_sheet.jpg`: quick visual crop QA.

```text
relative/path/to/crop.png<TAB>expected text
```

Keep generated crops, contact sheets, source indexes, labels, and any source
copies in the approved encrypted workspace; git-ignore does not replace
BitLocker/LUKS. Do not commit them.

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
`INCLUDE` or reviewed `EXCLUDE_LAYOUT`, plus a mode-`0600` reconciliation
ledger under the private ignored local root. Its exact header is:

```text
ledger_version,opaque_ref,stt,reason_category,workbook_snapshot_sha256,scan_reader_1,scan_value_1,scan_reader_2,scan_value_2,official_record_owner,owner_confirmed_value,resolved_citizen_id,approval_state,approved_at_utc,out_of_band_confirmed
```

Approved rows require matching scan/owner values, pairwise-distinct normalized
role strings, `APPROVED`, a UTC timestamp, and `out_of_band_confirmed=1`.
`INCOMPLETE` and `DISPUTED` rows never supply truth. These strings validate the
procedure but do not authenticate people or replace coordinator approval.

All commands below are current synthetic/development scaffolding only. They do
not implement or authorize a governed real-data run or governed holdout.

```bash
python tools/ocr-paddle/review_benchmark.py preview-xlsx --local-root <ignored-local-root> --run <prep-run> --stt-map <stt_map.local.csv> --ledger <reconciliation.local.csv> --official-root <approved-workbook-root> --official-xlsx <official.xlsx> --source-root <approved-pdf-root> --predictions <predictions.local.csv> --out <preview.local.xlsx> --ignored-out <preview-ignored.local.csv>
python tools/ocr-paddle/review_benchmark.py candidates --local-root <ignored-local-root> --run <prep-run> --stt-map <stt_map.local.csv> --ledger <reconciliation.local.csv> --official-root <approved-workbook-root> --official-xlsx <official.xlsx> --source-root <approved-pdf-root> --predictions <predictions.local.csv> --out <candidates.local.csv> --ignored-out <ignored.local.csv>
python tools/ocr-paddle/review_benchmark.py seal-split --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --out <split.local.csv>
python tools/ocr-paddle/review_benchmark.py review-xlsx --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --partition train --out <train-review.local.xlsx>
python tools/ocr-paddle/review_benchmark.py review-xlsx --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --partition dev --out <dev-review.local.xlsx>
python tools/ocr-paddle/review_benchmark.py review-xlsx --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --partition holdout --out <holdout-review.local.xlsx>
python tools/ocr-paddle/review_benchmark.py evaluate --local-root <ignored-local-root> --candidates <candidates.local.csv> --seed <seed.local> --split <split.local.csv> --review-xlsx <holdout-review.local.xlsx> --out <metrics.local.csv>
```

In the current synthetic/development flow, candidates use read-only sheet-1
date/name cells plus valid workbook CCCD or approved ledger CCCD under the
versioned precedence rule. Manifest labels no longer supply truth or train-only
pins. Candidate and preview metadata bind the canonical source-inventory,
workbook, ledger, and precedence values, so a changed binding invalidates old
split/review metadata. Every mutable input and output
must be inside `--local-root`; that directory is mode `0700`, and generated
files are mode `0600`. Source PDFs remain read-only external inputs. The
official workbook may also remain external, but a copy inside the repository
or another project-controlled workspace is a mutable workspace artifact and
requires BitLocker/LUKS destination preflight before copying. No unencrypted
temp/copy is allowed. External originals use explicitly approved paths,
least-privilege read-only access, containment and applicable type/signature
checks, before/after digests, and no-write proof.

`prepare_dataset.py`, `candidates`, and `preview-xlsx` now enforce the shared
controlled-original preflight before source use. PDF/XLSX type checks, effective
read-only access, no-symlink containment, stable identity, and before/after
canonical SHA-256 inventory are covered by synthetic tests. Verified retained
descriptors, not re-opened pathnames, feed Poppler and openpyxl. This proves the
tool read the inventoried bytes and observed no content/identity change; actual
approved-path/ACL/audit no-write evidence on the governed Ubuntu and Windows
source stores remains a human/platform gate.

Before a governed write, the OCR tools require an existing, non-symlink
workspace root with verified LUKS1/LUKS2 identity on every Linux backing-device
branch, or exactly one BitLocker volume that is `FullyEncrypted` with protection
`On` on Windows. Probe errors and unsupported platforms fail closed before a
workspace directory, temporary file, or output is created. Synthetic and plain-
ext4 fail-closed verification now cover the guard; actual LUKS/BitLocker success
proof, Windows private-permission proof, and governed source-store approval/ACL
evidence remain pending. Do not run real governed data until every remaining
gate passes.

Governed holdout custody and one-shot cross-OS evaluation are also pending. The
direct holdout `review-xlsx` and `evaluate` commands above are synthetic/dev-only
and must not be used for a governed real holdout. In the governed contract, the
data coordinator is primary reviewer for all three labels and the time-bounded
designated distinct human is secondary reviewer. The coordinator alone runs one
atomic blinded event: one Ubuntu 24.04 execution and one Windows 11 execution
against identical sealed inputs, parity comparison, then one aggregate metric/
pass-fail computation, with no retry or partial re-evaluation. Any failure,
interruption, unauthorized access, copy, disclosure, feedback, or extra
execution retires the holdout and requires 50 fresh group-disjoint real cases.

## Governed real-run contract (not implemented)

A governed run remains blocked until all of the following are implemented and
proven:

- At least 220 eligible real person groups remain after every dedupe, grouping,
  layout, reconciliation, encryption, and path filter. All 16 conflicts use the
  approved ledger-precedence process; prior local labels are never imported or
  pinned as truth.
- All three fields have complete required primary/secondary review, including
  every holdout case and the exact 24 train/6 dev sample. One versioned
  canonicalizer is frozen for labels and predictions.
- One frozen candidate passes all 30 dev cases at `30/30` `citizen_id`, at least
  `29/30` `birth_date`, at least `27/30` canonical `full_name`, with zero
  missing/invalid predictions and zero processing failures. Dev-only `Rõ`
  thresholds require 100% precision and coverage of at least `24/30`, `24/30`,
  and `21/30` respectively.
- The one-shot 50-case holdout reaches at least `49/50`, `48/50`, and `45/50`
  exact matches respectively, with exact row reconciliation and zero processing/
  path failures. Every field marked `Rõ` has 100% precision, with coverage of at
  least `40/50`, `40/50`, and `35/50`; one false `Rõ` fails the event.
- Failure, interruption, compromise, or extra execution retires the holdout.
  Replacement starts only after explicit user approval and uses 50 fresh,
  group-disjoint real cases.
- Canonical model, configuration, supported-layout fingerprint, and
  canonicalizer identities match across OSs. The `win-x64` and `linux-x64`
  runtime/RID bundles each have their own signed digest bound into one release
  manifest; their runtime binary digests need not match. The release manifest
  also binds the dataset seal, runtime, addon, app build, and SBOM/license
  evidence. A change to any bound item invalidates the relevant approval and
  creates a new release. Each customer still requires a separate deployment
  manifest, exact-machine acceptance, and UAT.

Before governed holdout access, deduplicate candidates with identical SHA-256
manifest digests. Rank the remaining candidates by higher `citizen_id`,
`birth_date`, and canonical-normalized `full_name` exact match, then lower
aggregate CER, smaller total uncompressed logical manifest bytes, smaller signed
archive bytes, lower CPU p95, and finally the lexicographically smallest SHA-256
manifest digest. Freeze the selected
candidate, digest, manifest, metric definitions, and ordering before holdout;
holdout results never select or replace a model.

For each target field, dev-only status calibration selects the confidence
threshold that maximizes `Rõ` coverage subject to 100% precision; equal-coverage
thresholds choose the higher threshold. Before holdout, dev `Rõ` coverage must
be at least `24/30` `citizen_id`, `24/30` `birth_date`, and `21/30` canonical-
normalized `full_name`. Freeze those thresholds with the selected model,
runtime, configuration, and preprocessing. These downstream model/status rules
do not determine US-075 completion.

The current synthetic/development sealing command demonstrates selection of
exactly 200 person groups and a 120/30/50 train/dev/holdout split; it is not a
claim of 200 human-verified labels or a governed cohort. Governed runs do not
import or pin prior manifest labels.
Review workbooks are partition-specific; governed holdout review uses the
coordinator primary plus designated distinct secondary described above. The
preview command is intentionally non-evaluable. The
terminal and metrics CSV contain aggregate-only results. Run the synthetic-only
check with:

Reviewer names are self-declared audit metadata, not authenticated identities.
Confirm distinct-human review out of band with explicit user approval.

```bash
python tools/ocr-paddle/review_benchmark.py --self-test
```

Synthetic fixtures may use train-only pins to exercise fail-closed behavior.
Governed real runs never import or pin prior labels: every blank, invalid, or
conflicting workbook value follows the approved STT-linked reconciliation ledger
precedence before eligibility, sealing, review, or metrics.

## Scope

- Baseline: PaddleOCR PP-OCRv5 mobile recognition.
- First target: Vietnamese Latin text and numeric fields.
- Dataset prep currently targets page 1 fixed fields only; add page 2 boxes
  after page 1 crop quality is proven.
- Long fields use wider recognition input (`3x48x960`) to avoid over-compressing
  names plus CCCD numbers.
- Skip app integration until OCR reaches acceptable review metrics.
- Skip full-page VLM OCR for customer laptops.
