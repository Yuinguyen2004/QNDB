# Exec Plan

- Add `source_raw_json` to `QuanNhan` and schema version 3 migration.
- Copy staged sheet 1 `RawJson` into created/updated personnel during commit.
- Export stored `sheet1_cells` back into the official sheet 1 rows.
- Show selected personnel's non-empty visible template fields in the Avalonia UI.
- Verify with focused tests, full `dotnet test`, and CLI import/export smoke.
