# Design

## Domain Model

No entity changes. Full sheet 1 values are stored in `import_row.raw_json`.

## Application Flow

`OfficialTemplateStager` reads template inspection metadata and writes one `sheet1_cells` array for sheet 1 rows. Existing `full_name_raw` and `citizen_id_raw` remain unchanged.

## Interface Contract

No new UI or CLI command in this story.

## Data Model

No schema change. `raw_json` gets additional structured content.

## UI / Platform Impact

Future review and CRUD screens can render fields from `sheet1_cells`.

## Observability

No additional audit records in this story because import commit behavior is unchanged.

## Alternatives Considered

1. Add one database column per official Excel column. Rejected for this slice because the pilot first needs lossless staging and review.
