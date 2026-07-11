# Todo

## OCR Core Pilot Dataset Foundation

- [x] Lock the user-approved review-only validation architecture: local/ignored
  PII, read-only official workbook, person-group splits, exact cohort sizes,
  pinned train groups, separate human review, and fail-closed metrics.
- [x] Create the local OCR branch and checkpoint only the existing OCR work.
- [x] Add explicit STT joins, reviewed layout exclusions, source-hash dedupe,
  person/STT grouping, and opaque case ids.
- [ ] Deterministically select exactly 200 eligible real person groups, pin the
  existing 16 verified groups to train, and seal 120 train/30 dev/50 holdout.
- [x] Generate separate ignored train/dev/holdout review-workbook tooling and a
  non-evaluable current-corpus preview with strict text/formula safety.
- [ ] Enforce primary review on every label, distinct secondary review on every
  holdout label, and at least 200 verified nonblank real CCCDs.
- [x] Add exact-row aggregate evaluation where missing/invalid predictions are
  mismatches and contribute to CER, while invalid confirmed labels fail.
- [x] Verify atomic/private ignored-root output, official hash stability,
  deterministic reruns, LibreOffice openability, stdout/stderr privacy, and
  git-ignore containment.
- [ ] Record aggregate evidence only after every completion gate passes; do not
  use the current-corpus preview as model-readiness evidence.

Review:

- Final tooling passed `py_compile`, synthetic self-test, independent
  fail-closed review, and `git diff --check`.
- The official workbook still has 299 unique STTs and 156 valid CCCDs; its
  SHA-256 remained unchanged after all read-only checks.
- The current local map contains 20 included units and one explicit A3 layout
  exclusion, but it cannot be accepted as ground truth: all 16 prior verified
  CCCD groups require manual resolution against the workbook. Eight disagree
  with a valid workbook CCCD and eight have blank or invalid workbook CCCD.
- Final candidate generation correctly created no new candidate, preview,
  split, or metric output after detecting the conflict. No model training or
  app integration may start from this mapping.
- Reviewer names in generated XLSX files are self-declared metadata, not an
  authentication mechanism. Distinct-human holdout review remains an explicit
  out-of-band coordinator and user-approval gate.
- Private root/file modes are `0700`/`0600`; git-ignore and aggregate privacy
  scans passed with zero detected local-value leakage or partial failure output.
- LibreOffice opened and round-tripped the non-evaluable preview with no stderr
  or ZIP repair. The full repository test suite passed `137/137`.
- Final Codex Security working-tree diff scan completed with full file coverage
  and zero reportable findings after CSV formula neutralization and explicit
  reviewer-identity limitation documentation.

## OCR Local Lab App Readiness Review

- [x] Read the current Harness matrix, OCR stories, and working-tree status.
- [x] Verify OCR benchmark evidence and privacy constraints independently.
- [x] Trace whether the OCR lab is integrated into the app and identify release blockers.
- [x] Record an evidence-backed readiness verdict and smallest next step.

Review:

- Verdict: lab-only; do not add the current OCR recognizer to the app yet.
- Fresh numeric-ensemble run completed 378 crops with zero processing errors;
  numeric shape coverage was `55/84`, but CCCD exact-match remained `0/16`.
- The app and CLI contain no OCR runtime path, model packaging, OCR review gate,
  or OCR-to-personnel mapping. Existing `137/137` .NET tests passed and cover
  the current non-OCR app behavior.
- Smallest next gate: improve and validate exact-match on representative held-out
  labels, then add a review-only pilot path before any automatic personnel write.

## OCR CCCD Local Exact-Match Labels

- [x] Record the high-risk intake and US-074 local-label story packet.
- [x] Inventory the prepared run, label target, and deterministic source keys
  without printing names, filenames, CCCD values, or OCR text.
- [x] Generate a local-only preview change list for CCCD labels and isolate any
  ambiguous or multi-side rows for visual verification.
- [x] Apply only verified CCCD labels to a backed-up local manifest copy.
- [x] Add or reuse the smallest aggregate-only exact-match evaluator needed for
  the labeled manifest.
- [x] Validate label coverage, exact-match counts, local-only privacy, and
  tracked-file diffs; document the result without exposing raw identifiers.

Review:

- Reviewed all 21 CCCD targets locally: 16 verified 12-digit labels, 3 blank
  fields, 1 ambiguous value left unlabeled, and 1 non-page-1 A3 side excluded.
- Backed up the original manifest byte-for-byte, then atomically changed only
  the 16 verified label cells. Local labels, backup, crops, and predictions
  remain ignored.
- Added aggregate-only CCCD exact-match columns to the existing benchmark.
  Labels are joined by the full composite key and never copied to prediction
  CSV or terminal output.
- Numeric-tuned and numeric-ensemble both measured `0/16` exact-match. Their
  prior shape-only results remain `6/21` and `7/21`, proving those valid-shape
  predictions were not correct identifiers.
- `py_compile`, self-test, both 378-crop runs, key/ignore/privacy checks, and
  `git diff --check` passed. Independent privacy review found no label leakage
  or metric issue; its one low path-containment finding was fixed with a shared
  resolve-within guard and revalidated on the full ensemble run.

## OCR CCCD Recovery Iteration

- [x] Record the normal-lane intake and US-073 benchmark-only story.
- [x] Measure CCCD failures with aggregate-only output and use local labels for
  exact-match evaluation when available.
- [x] Test the smallest useful crop, preprocessing, and installed-model
  variants on the current prepared run.
- [x] Keep only the minimal variant that improves the CCCD metric.
- [x] Rerun local checks and document aggregate-only evidence.

Review:

- The prepared run has `0/21` CCCD labels, so results are valid-shape coverage,
  not exact-match accuracy.
- Native-aspect, blue-mask, and shifted-box trials each added the same one key;
  their combined coverage remained `7/21`.
- Retained only shifted box `(0.145, 0.288, 0.410, 0.335)`, reusing
  `en_PP-OCRv5_mobile_rec` at width `320` and the existing recognizer cache.
- Numeric-tuned remains `28/84` with CCCD `6/21`. Numeric-ensemble reached
  `55/84` (65.5%) with CCCD `7/21`, 378 rows, zero errors, and CCCD attempts
  split as current `20` and shifted `1`.
- `py_compile`, self-test, numeric-tuned and numeric-ensemble benchmarks, and
  `git diff --check` passed. No exact-match claim or app integration was made.

## OCR Local Lab Accuracy Iteration

- [x] Record US-072 story context for the local OCR lab improvement.
- [x] Measure current numeric-field failures without printing raw filenames,
  CCCD, or field values.
- [x] Improve the smallest OCR lab layer that moves the metric above 50% on
  the current local dataset.
- [x] Rerun the local benchmark and quick checks.
- [x] Document aggregate-only results and next limit before real runs.

Review:

- Added `--numeric-ensemble` to `tools/ocr-paddle/baseline_recognize.py`.
  It leaves the default and `--numeric-tuned` profiles comparable, keeps raw
  predictions local-only, and adds date-line fallback crops plus numeric
  extraction for birth day/month/year.
- Existing numeric-tuned aggregate on the 21-crop numeric target set remains
  `birth_day 12/21`, `birth_month 7/21`, `birth_year 3/21`, and
  `citizen_id 6/21`, or `28/84`.
- Numeric-ensemble aggregate on the same prepared run improved to
  `birth_day 19/21`, `birth_month 16/21`, `birth_year 13/21`, and
  `citizen_id 6/21`, or `54/84` (64.3%).
- Validation passed: `py_compile`, `baseline_recognize.py --self-test`,
  numeric-tuned run, numeric-ensemble run, and `git diff --check`.
- Next limit: CCCD remains only `6/21`; do not run real app intake until CCCD
  has its own improvement path or a human review gate explicitly accepts that
  weakness.

## OCR Numeric Crop Tightening

- [x] Evaluate page 1 crop boxes for `birth_day`, `birth_month`, `birth_year`,
  and `citizen_id`.
- [x] Keep existing day/month/CCCD crop boxes where tighter boxes reduced
  recognition.
- [x] Widen the birth-year crop after testing showed it was the only crop
  adjustment that improved the target metrics.
- [x] Add a numeric-tuned OCR profile for date and CCCD crops.
- [x] Rerun local PaddleOCR baseline and compare aggregate numeric-shape counts
  against baseline `10/21`, `4/21`, `1/21`, and `0/21`.
- [x] Document the result without printing raw source filenames or field values.

Review:

- Tighter static boxes were tested for `birth_day`, `birth_month`,
  `birth_year`, and `citizen_id`; day/month/CCCD tighter boxes reduced
  recognition, so those boxes remain unchanged.
- The committed `birth_year` box is widened from `(0.505, 0.248, 0.650,
  0.295)` to `(0.485, 0.238, 0.660, 0.302)`.
- Added `--numeric-tuned` to `tools/ocr-paddle/baseline_recognize.py`.
  It keeps the default baseline unchanged and uses field-specific mobile OCR
  settings only when requested.
- Final numeric-tuned result on the same 20-PDF batch:
  `birth_day` improved from 10/21 to 12/21, `birth_month` improved from 4/21
  to 7/21, `birth_year` improved from 1/21 to 3/21, and `citizen_id` improved
  from 0/21 to 6/21.
- Validation run: `tools/ocr-paddle/data/prep/20260708-170558` produced 20 PDFs,
  21 page images, 378 crops, and a 378-crop numeric-tuned baseline with no
  per-crop errors. Raw predictions remain local-only and ignored.

## OCR Crop QA And Baseline

- [x] Generate a 20-PDF local crop QA run from `data/training/`.
- [x] Inspect crop output structurally without exposing raw field values.
- [x] Add a minimal PaddleOCR crop recognition baseline script.
- [x] Run the baseline on the 20-PDF crop manifest and write local ignored
  predictions plus aggregate stats.
- [x] Decide which fields should be labeled or fine-tuned first.

Review:

- Generated local run `tools/ocr-paddle/data/prep/20260708-162546`.
- Crop QA produced 20 PDFs, 21 page images, 378 crops, 18 fields, and no
  missing crop files. One PDF produced an extra page unit after two-up split.
- Added `tools/ocr-paddle/baseline_recognize.py`. It writes predictions to
  `paddle_baseline_predictions.local.csv` and aggregate stats to
  `paddle_baseline_summary.csv` inside the ignored run folder.
- Baseline validation passed: `py_compile`, `git diff --check`, synthetic
  baseline self-test, and 378-crop batch run. Batch runtime was about 11s with
  zero per-crop errors.
- Aggregate numeric-shape result shows crop quality is not ready for fine-tune:
  `birth_day` valid numeric shape 10/21, `birth_month` 4/21, `birth_year` 1/21,
  `citizen_id` 0/21, `phone` 0/21, and `issue_date` 0/21.
- Decision: do not fine-tune on this crop set yet. First tighten or split crop
  boxes for numeric fields so handwritten values are isolated from printed
  labels, dotted lines, and neighboring form text.
- First labeling/fine-tune priority after crop tightening: birth date fields
  and CCCD because they are easy to validate mechanically. Full name comes next;
  long address/free-text fields should wait until crop alignment and numeric
  recognition are stable.

## OCR Dataset Prep Script

- [x] Commit the current PaddleOCR lab setup checkpoint before adding dataset prep code.
- [x] Add a local PDF-to-field-crop dataset prep script under `tools/ocr-paddle/`.
- [x] Document the script usage and ignored output locations.
- [x] Run syntax checks and a small local dry run without printing raw field values.

Review:

- Checkpoint commit created: `9bad165 Add PaddleOCR lab checkpoint`.
- Added `tools/ocr-paddle/prepare_dataset.py` for local fixed-field crop prep.
- Script defaults to `data/training/`, writes ignored runs under
  `tools/ocr-paddle/data/prep/<run-id>/`, and uses doc ids instead of source
  filenames in crop names.
- Current crop set is intentionally page 1 only. Add page 2 boxes after page 1
  crop QA is accepted.
- Validation passed: `py_compile`, script `--self-test`, `git diff --check`,
  and a 2-PDF dry run produced 2 page images, 36 field crops, a review manifest,
  and a contact sheet without printing source filenames or OCR field values.

## Hugging Face Skill Routing For OCR

- [x] Read installed HF-related skills and classify usefulness for current OCR.
- [x] Check whether the `hf` CLI binary is installed.
- [x] Choose the smallest useful subset for the local, sensitive-data workflow.

Review:

- Use now: `hf-cli` guidance only for local Hub/cache commands when needed;
  the `hf` binary is not installed, and no Hub upload/login is needed for the
  current sensitive customer PDFs.
- Use now: `huggingface-datasets` concepts for dataset shape/validation, but
  keep the actual OCR crop dataset local under ignored folders.
- Use later: `huggingface-vision-trainer` only if fixed template crops fail and
  we need a small detector/segmenter for fields; start candidates are
  `ustc-community/dfine-small-coco` for detection or
  `timm/mobilenetv3_small_100.lamb_in1k` for classification.
- Use later: `hf-mem` only for Hub safetensors/GGUF model sizing; it does not
  apply to current PaddleOCR `.pdiparams` weights.
- Use later: `huggingface-community-evals` only for LLM/VLM evals; current OCR
  needs a custom local field/CER evaluator instead.
- Skip for this OCR path: `huggingface-llm-trainer`, `trl-training`, and
  `huggingface-trackio`; they are useful for future assistant/LLM work or cloud
  training, not for the offline crop-recognition baseline.

Next:

- Build local dataset prep/eval scripts first. Revisit `huggingface-vision-trainer`
  only if template alignment/crop heuristics are not enough.

## PDF Training Batch Inspection

- [x] Inventory files under `data/training/`.
- [x] Check page counts, PDF health, and batch size.
- [x] Render representative pages for layout/OCR suitability review.
- [x] Summarize training readiness without exposing raw personal data.

Review:

- Batch contains 197 PDF files under one training folder, total size 234 MB.
- All 197 PDFs are readable, unencrypted, image-only scans with no text layer.
- Page count: 196 files have 2 pages; 1 file has 4 pages; total 396 pages.
- Scan source is consistent: `TOSHIBA e-STUDIO457`, `SECnvtToPDF V1.0`.
- Embedded images are 300 DPI RGB JPEG. Most pages are A4 scans
  2473x3497; 3 files are A3/two-up style outliers at 4953x3497.
- Rendered representative pages show a mostly fixed QNDB form layout with
  legible handwriting and enough consistency for crop-field recognition.
- BBox check shows A3 outliers must be normalized by content bbox before fixed
  crops; most A4 pages are suitable for template crop/alignment.
- Filename pattern is useful as a weak full-name seed: every file has an
  ordinal prefix, non-ASCII Vietnamese name text, and most have a date suffix.
- No raw names, CCCD, or personal field values were copied into this review.

Next:

- Build an ignored local dataset-prep script that renders PDFs, normalizes A3
  pages to the content bbox, crops known fields, and emits local label review
  files under `tools/ocr-paddle/data/`.

## Lightweight OCR Fine-Tune Prep

- [x] Add a minimal PaddleOCR lab setup outside the product app.
- [x] Install/download the baseline lightweight recognition model locally.
- [x] Run a smoke check that proves Latin-name and 12-digit OCR can execute.
- [x] Document validation result and next dataset step.

Review:

- Added `tools/ocr-paddle/` with local setup, pinned PaddleOCR CPU dependencies,
  and a recognition-only smoke script.
- Setup creates `.ocr-paddle-venv` and caches model files under
  `tools/ocr-paddle/models/`, both ignored by git.
- Validation passed: `tools/ocr-paddle/setup.sh` installed dependencies,
  downloaded `latin_PP-OCRv5_mobile_rec`, and recognized `Nguyen Van An
  012345678901` using input shape `3x48x960`.
- Full OCR detector path hit a Paddle oneDNN runtime error on
  `PP-OCRv5_mobile_det`; current plan intentionally avoids detector for fixed
  forms and uses crop-field recognition first.
- Next dataset step: place customer PDFs under `tools/ocr-paddle/data/`, render
  pages, crop known fields, and create PaddleOCR label files in
  `crop_path<TAB>expected text` format.

## Scan/PDF/Image Intake Removal Review

- Removed the remaining app-side scan/PDF/image intake branches and labels.
- Deleted the local sidecar tooling, calibration outputs, benchmark outputs, and related story packets.
- Deleted the C# sidecar service and its tests.
- Removed local Ollama vision models used for the failed experiment.
- Validation passed: repository scan found no remaining scan-text/model experiment keywords outside build artifacts.
- Validation passed: `ollama list` is empty after removing the local vision model.
- Validation passed: `dotnet build ReserveForce.sln` succeeded with 0 warnings and 0 errors.
- Validation passed: `dotnet test ReserveForce.sln --no-build` passed 137 tests.
- Validation passed: `timeout 10s dotnet run --project src/ReserveForce.App/ReserveForce.App.csproj --no-build` reached timeout with no stderr.

## Hugging Face Skills Install

- [x] Install OCR/local fine-tune skills: `huggingface-vision-trainer`, `huggingface-datasets`, `hf-mem`, `hf-cli`, `huggingface-community-evals`.
- [x] Install future LLM fine-tune skills: `huggingface-llm-trainer`, `trl-training`, `huggingface-trackio`.
- [x] Verify installed skill directories exist.
- [x] Document result and restart note.

Review:

- Installed 8 Hugging Face skills into `/home/nguyenthanhhuy/.codex/skills`.
- Verification passed: every installed skill has `SKILL.md`.
- Restart Codex before relying on the newly installed skills in a fresh task.
