# Design

## Approach

Store the official sheet 1 row JSON on `quan_nhan.source_raw_json`.

This reuses the existing staging payload, avoids adding 90+ schema columns, and keeps the current searchable/editable fields (`full_name`, `citizen_id_normalized`) as first-class columns.

## Limits

Read-only field coverage first. Individual template-field editing can split selected fields into typed columns later when query/edit requirements are clear.
