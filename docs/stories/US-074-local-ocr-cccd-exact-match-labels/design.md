# Design

## Domain Model

Within this historical ignored benchmark only, the existing manifest row is the
local label source:
`doc_id`, `page`, `side`, `field`, `crop_path`, and `label`.
It is not dataset-truth authority for the governed US-075 workflow.

## Application Flow

```text
local source/workbook read-only
  -> deterministic candidate mapping
  -> local preview and ambiguity review
  -> backed-up manifest label fill
  -> existing recognizer
  -> aggregate labeled/exact-match summary
```

## Interface Contract

The CLI keeps raw prediction output local-only. Terminal and summary output add
only aggregate label coverage and exact-match counts.

## Data Model

No database or workbook changes. Labels remain in the ignored local CSV and
must preserve leading zeros as text.

## UI / Platform Impact

None.

## Observability

Only aggregate row counts, match counts, errors, and validation status may be
recorded in tracked evidence.

## Alternatives Considered

1. A new label database was rejected; the existing manifest column is enough.
2. OCR predictions as labels were rejected because they would invalidate the
   exact-match benchmark.
