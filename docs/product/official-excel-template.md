# Official Excel Template

## Source Workbook

- File: `QNDB_đợt_2_final.xlsx`
- Format: `.xlsx`
- VBA/macros: none detected
- Sheets: 11
- Hidden lookup sheets: `DuLieuThamChieu`, `DataSelect`
- Defined names: `ListPX_79`
- Data starts at row 8 on visible business sheets.
- Header rows use merged cells across rows 6 and 7.
- The workbook contains personnel-like data, so do not publish it or copy row values into docs, tests, screenshots, or commits.

## Required Sheet Set

The official workbook matches the sheet list in `SPEC_v0.3.md`:

1. `1.Thông tin chung`
2. `2.Thông tin thân nhân`
3. `3.Quá trình cấp thẻ định danh`
4. `4.Thông tin đăng ký ngạch dự bị`
5. `5.Thông tin sắp xếp đơn vị DBĐV`
6. `6.Thông tin tăng giảm`
7. `7.Thông tin đăng ký vắng mặt`
8. `8.Thông tin đăng ký di chuyển`
9. `9.Quá trình huấn luyện ngạch DB`
10. `DuLieuThamChieu`
11. `DataSelect`

## Template Preservation Rules

Import/export code must preserve:

- Sheet names and order.
- Hidden lookup sheets.
- Hidden helper/code columns.
- Hidden rows.
- Merged row 6/7 headers.
- Data validation ranges.
- Freeze panes and filters where present.
- Print area where present.
- Column widths, row heights, and cell styles.

Hidden columns are live template fields, especially code columns paired with visible Vietnamese names.

## Observed Business Sheet Shape

| Sheet | Shape | Data rows with STT | Data rows with CCCD | Hidden columns | Data validations |
| --- | ---: | ---: | ---: | --- | ---: |
| `1.Thông tin chung` | 1415 x 94 | 299 | 156 | 30 | 189 |
| `2.Thông tin thân nhân` | 8 x 20 | 0 | 0 | 3 | 3 |
| `3.Quá trình cấp thẻ định danh` | 8 x 13 | 0 | 0 | 1 | 1 |
| `4.Thông tin đăng ký ngạch dự bị` | 1413 x 13 | 299 | 156 | 5 | 8 |
| `5.Thông tin sắp xếp đơn vị DBĐV` | 1413 x 28 | 299 | 156 | 4 | 13 |
| `6.Thông tin tăng giảm` | 8 x 23 | 0 | 0 | 3 | 3 |
| `7.Thông tin đăng ký vắng mặt` | 8 x 22 | 0 | 0 | 1 | 3 |
| `8.Thông tin đăng ký di chuyển` | 8 x 24 | 0 | 0 | 2 | 4 |
| `9.Quá trình huấn luyện ngạch DB` | 8 x 25 | 0 | 0 | 2 | 2 |

## Import Implications

- `STT` is required for workbook-local row alignment.
- CCCD is present for only part of the populated rows, so import matching must support empty CCCD.
- Sheets 1, 4, and 5 currently share 299 `STT` rows and 156 CCCD values.
- Canonical column mapping must combine row 6 and row 7 headers.
- Lookup validation sources point into `DuLieuThamChieu` and `DataSelect`; the app should extract lookup items from those sheets before validating imported values.

## Legacy Excel Export Mapping

Excel khác mẫu rows preserve their original columns in `quan_nhan.source_raw_json`. When exported into the official sheet 1 template, only legacy fields with a known official target are written:

| Legacy field | Official sheet 1 column |
| --- | --- |
| Birth year/date | `E` |
| Current address detail | `AF` |
| Rank | `AS` |
| Title | `AU` |
| Former unit | `AW` |

Phone numbers are preserved in `source_raw_json` but are not exported to sheet 1 because the official sheet 1 template has no phone-number column.

## Verification Evidence

Implemented evidence covers expected sheet order, row 6/7 merged headers,
hidden lookup/helper columns, validation ranges, and STT alignment across
sheets 1, 4, and 5. The export path starts from a template copy; package and
smoke evidence confirms a fake 11-sheet workbook retains hidden lookup sheets
and opens in LibreOffice.

The official workbook itself remains private. Evidence uses structural checks
and fake fixtures only. Current proof details are in
[../PROJECT_STATUS.md](../PROJECT_STATUS.md) and US-001/US-034/US-061/US-064.
