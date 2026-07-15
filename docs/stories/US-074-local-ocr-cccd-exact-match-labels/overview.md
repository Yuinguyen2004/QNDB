# US-074 Local OCR CCCD Exact-Match Labels

## Historical Intake Baseline

Prepared run `20260708-170558` has 21 CCCD crops and no CCCD labels, so the
benchmark can report only 12-digit shape coverage.

## Historical Intended Outcome

All 21 CCCD targets are locally reviewed and classified. Valid 12-digit labels
are stored in the ignored manifest, and the OCR benchmark reports aggregate
exact-match counts without printing raw labels, predictions, source names, or
filenames.

## Affected Users

- Local benchmark maintainer.

## Affected Product Docs

- None. This remains benchmark-only tooling outside the product app.

## Non-Goals

- Product OCR intake or app integration.
- Committing customer labels, crops, source indexes, or predictions.
- Editing the official QNDB workbook.
