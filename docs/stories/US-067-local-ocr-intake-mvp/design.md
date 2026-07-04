# Design

## Domain Model

OCR intake is a source type, not a separate personnel model. It produces draft personnel rows with the same important fields used by legacy Excel intake:

- full name
- citizen ID
- birth year/date
- rank
- title
- former unit
- current address
- phone

Rows keep OCR-specific metadata in source JSON:

- source type
- source file name/path
- page number
- raw OCR text
- extracted field candidates
- confidence values when available
- parser version
- engine name/version when available

OCR rows should also include the existing `sheet1_cells` shape where an official template target exists. The quality scanner, selected-person detail display, and exporter already understand that structure.

For soft-duplicate detection, OCR should keep compatibility keys used by legacy rows where possible:

- `legacy_birth_raw`
- `legacy_current_address_raw`
- `legacy_phone_raw`
- `legacy_rank_raw`
- `legacy_title_raw`
- `legacy_former_unit_raw`

## Application Flow

1. User selects a PDF/PNG/JPG/JPEG file.
2. App validates file type and limits.
3. App invokes the local OCR sidecar.
4. Sidecar returns pages, text blocks, rows, field candidates, confidence, warnings, and errors.
5. App maps OCR rows into the existing review/draft row model and stages them as sheet `1.Thông tin chung`.
6. User edits fields and confirms warnings.
7. Existing commit behavior writes reviewed rows to the encrypted database.
8. Existing export behavior writes committed records into the official template.

## Interface Contract

The C# app should call a local process with a stable JSON boundary.

Request:

```json
{
  "request_id": "uuid",
  "source_path": "/absolute/path/input.pdf",
  "mode": "auto",
  "max_pages": 20,
  "max_rows": 200,
  "lang": "vi",
  "prefer_gpu": false,
  "emit_debug_artifacts": false
}
```

Response:

```json
{
  "request_id": "uuid",
  "status": "ok",
  "source_kind": "pdf-text|pdf-scan|image|mixed-pdf",
  "engine": {
    "sidecar_version": "0.1",
    "ocr_recognizer": "vietocr-seq2seq",
    "layout_engine": "deepdoc-dla",
    "table_engine": "deepdoc-tsr"
  },
  "pages": [
    {
      "page_number": 1,
      "parse_mode": "native_text|ocr",
      "plain_text": "raw page text",
      "warnings": []
    }
  ],
  "draft_rows": [
    {
      "row_number_hint": 1,
      "full_name_raw": "Nguyen Van A",
      "citizen_id_raw": null,
      "legacy_birth_raw": "1965",
      "legacy_current_address_raw": "Phuong Nhieu Loc",
      "legacy_phone_raw": "0900000000",
      "legacy_rank_raw": "Dai ta",
      "legacy_title_raw": "Can bo huu tri",
      "legacy_former_unit_raw": "Don vi X",
      "sheet1_cells": [],
      "ocr_meta": {
        "page_number": 1,
        "table_id": "t1",
        "bbox": [0, 0, 100, 20],
        "confidence": 0.91,
        "candidates": {}
      },
      "warnings": ["missing_citizen_id", "low_confidence_title"],
      "source_text": "row-level OCR text"
    }
  ],
  "warnings": [],
  "errors": []
}
```

Error response:

```json
{
  "request_id": "uuid",
  "status": "error",
  "engine": {
    "sidecar_version": "0.1",
    "ocr_recognizer": "vietocr-seq2seq",
    "layout_engine": "deepdoc-dla",
    "table_engine": "deepdoc-tsr"
  },
  "pages": [],
  "draft_rows": [],
  "warnings": [],
  "errors": ["missing_model"]
}
```

Text PDF handling should be page-level `auto`: use native text first when `pdftotext` returns usable rows, and rasterize only sparse or failed pages. Scanned PDFs and images go through layout/table/OCR. If table parsing fails, return page text/blocks so UI can fall back to manual review instead of creating a bad batch.

## Data Model

No new first-class DB columns are planned for MVP. OCR source metadata should live in existing source JSON fields unless discovery proves an existing table cannot preserve pending row metadata.

Do not store source image binary data in the database.

`MinimalImportCommitter` currently commits rows from official sheet `1.Thông tin chung`, so OCR staging must preserve that sheet name or update the shared import path deliberately.

## UI / Platform Impact

Avalonia adds a small OCR intake card near existing import controls:

- select PDF/scan/image file
- run OCR
- status text
- error text
- optional source text preview for pages or failed table parsing

The existing review grid remains the primary correction and commit surface.

## Observability

- UI status reports simple phases: checking file, OCR page X/Y, splitting rows, ready for review, OCR error.
- Local process stderr/stdout should be captured enough to show actionable setup errors.
- Existing audit remains tied to commit actions, not raw OCR attempts.

## Alternatives Considered

1. Tesseract CLI. Simpler dependency, but weaker fit for Vietnamese and handwriting/table scan needs.
2. Cloud OCR. Better managed models, but rejected because data must stay local.
3. New OCR-specific review screen. More control, but unnecessary for MVP because existing review rules already cover correction-before-commit.
4. Full RAGFlow app. Too heavy for MVP; use DeepDoc as the local layout/table/OCR reference inside a narrow sidecar.
