# US-067 Local OCR Intake MVP

## Current Behavior

The app imports personnel from the official Excel template and from legacy Excel workbooks. Both paths stage rows for review before committing to the encrypted database.

The app does not yet import personnel from PDF, scanned images, or photographed table-list documents.

## Target Behavior

Add a local-only OCR intake path for PDF, PNG, JPG, and JPEG files that contain printed or clearly structured personnel lists. The app runs a local VietOCR + DeepDoc sidecar, extracts candidate personnel rows, stages them in the existing review flow, and requires user review before commit.

The MVP proves the flow on synthetic local PDF/image fixtures before customer-file calibration.

## Affected Users

- Local desktop operator preparing QNDB personnel records from scanned or photographed lists.

## Affected Product Docs

- `docs/product/*` when product docs are refreshed for the final customer demo phase.
- `docs/stories/US-056-import-review-gate/*`
- `docs/stories/US-066-flexible-excel-intake.md`

## Acceptance

- The app accepts one PDF/PNG/JPG/JPEG file per OCR run.
- The OCR path stays local-only and never sends personnel data to a cloud service.
- PDF files with embedded text can be extracted without OCR when practical; scanned PDFs/images use the local sidecar.
- OCR tries to extract full name, CCCD, birth year/date, rank, title, former unit, current address, and phone.
- OCR output appears as editable draft rows in the existing review grid.
- Missing full name blocks commit; missing CCCD is a warning; invalid CCCD blocks or must be cleared during review.
- OCR source text, candidates, confidence when available, page, source file, and parser version are preserved in source JSON metadata.
- OCR failure does not create a pending batch and shows a clear UI status/error.
- Synthetic PDF/image flow proves choose file -> OCR -> review -> edit one field -> commit -> export.

## Non-Goals

- Cloud OCR.
- Automatic commit without review.
- Full customer packaging.
- Guaranteed handwriting accuracy.
- Free-form handwritten document support.
- Calibration against customer files before customer samples exist.
