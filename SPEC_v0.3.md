# SPEC.md — ReserveForce Manager v0.3

## 1. Product Vision

**ReserveForce Manager** is an offline Vietnamese desktop application that helps ward-level officers manage reserve-force personnel data and automate the process of converting messy input data into the official reserve-force Excel template issued by the higher command.

The application is not just a CRUD database tool.

Its main productivity value is:

```text
messy source data
→ local AI-assisted extraction
→ deterministic validation and normalization
→ user review
→ official Excel template export
```

The app must run fully offline and must protect sensitive personal data.

---

## 2. Product Name

Working name:

```text
ReserveForce Manager
```

Vietnamese UI name may be:

```text
Quản lý Quân nhân Dự bị
```

The final product name can be changed later.

---

## 3. Target Users

Primary users:

```text
Ward-level reserve-force officers
Ward commanders
Officers responsible for reserve-force personnel records
```

The users are not expected to be technical.

Therefore:

- The application UI must be in Vietnamese.
- Validation messages must be in Vietnamese.
- AI explanations and reports must be in Vietnamese.
- Technical terms should be hidden or translated into understandable Vietnamese.
- English should be used only for code, internal architecture, database names, and developer documentation.

---

## 4. Key Business Context

The current workflow is:

```text
The ward receives personnel lists from commanders or higher-level units.
The input may be an official Excel template, a non-standard Excel file, or handwritten paper.
If the source is paper, the officer may scan it and manually type the data.
The officer must eventually fill the official Excel template and send it back to the commander/higher unit.
```

The official Excel template is mandatory and issued by the higher command.

All wards must follow this template.

Therefore, the app must support:

```text
import official template
import non-official messy Excel
paste raw text
AI-assisted extraction
data validation
data quality review
conflict review
export official template
```

---

## 5. Product Positioning

The app should be treated as:

```text
An offline AI-assisted data automation tool for reserve-force personnel templates.
```

Not merely:

```text
A desktop CRUD database for personnel records.
```

The main value is reducing manual office work.

---

## 6. Scope

## 6.1 In Scope for v1

- Offline desktop app.
- Vietnamese UI.
- Single-user local database.
- Encrypted local database.
- Login and auto-lock.
- Official Excel template import.
- Official Excel template export.
- Non-official Excel import with AI-assisted column mapping.
- Paste raw text and extract candidate records using local LLM.
- Data normalization.
- Data quality scanner.
- Data quality review dashboard.
- CCCD validation.
- Conflict review when CCCD already exists.
- AI-assisted conflict explanation.
- AI-assisted Vietnamese report draft for missing/invalid data.
- Manual CRUD for personnel records.
- Backup and restore.
- Audit log.
- Demo mode with fake data only.

## 6.2 Out of Scope for v1

- Cloud AI API.
- Online sync.
- Multi-user LAN.
- Mobile app.
- Web app.
- Direct integration with higher command systems.
- Automatic SMS/Zalo messaging.
- Fully automated OCR pipeline.
- Voice input.
- AI agent that updates database without user approval.
- Full RBAC.

OCR may be added in a later phase. In v1, the app may accept OCR text pasted by the user, but it does not need to perform image-to-text OCR internally.

---

## 7. Language Requirement

The application must be designed for Vietnamese users.

### 7.1 User-Facing Language

All user-facing text must be Vietnamese:

- Window titles.
- Menu labels.
- Buttons.
- Form labels.
- Validation messages.
- Error messages.
- AI explanations.
- AI suggestions.
- Reports.
- Export summaries.
- Help text.
- Tooltips.

Examples:

```text
Dữ liệu cần rà soát
Thiếu CCCD
Thiếu ngày sinh
Dữ liệu từ file import khác với dữ liệu hiện tại
Giữ dữ liệu hiện tại
Cập nhật từ file import
Xuất template chính thức
```

### 7.2 Developer Language

Code, class names, database tables, internal enums, and technical documentation may use English.

This is intended to help AI coding agents, developers, and future maintainers work more effectively.

---

## 8. Official Excel Template Requirement

The official Excel template is a mandatory standard.

The app must preserve:

- Sheet names.
- Sheet order.
- Header structure.
- Multi-row headers.
- Merged cells.
- Column order.
- Data validation/dropdown sheets if present.
- Reference sheets.
- Cell formatting where possible.
- Expected date formats.
- Required fields marked by the template.

The app must support at least these sheets:

```text
1.Thông tin chung
2.Thông tin thân nhân
3.Quá trình cấp thẻ định danh
4.Thông tin đăng ký ngạch dự bị
5.Thông tin sắp xếp đơn vị DBĐV
6.Thông tin tăng giảm
7.Thông tin đăng ký vắng mặt
8.Thông tin đăng ký di chuyển
9.Quá trình huấn luyện ngạch DB
DuLieuThamChieu
DataSelect
```

Export must generate a workbook that can be sent back to the commander/higher unit.

---

## 9. Identity and CCCD Rules

The application must not use CCCD as the primary key.

Rules:

```text
CCCD may be empty.
If CCCD exists, it must be exactly 12 numeric characters.
If CCCD exists, it must be unique.
Many records may have empty CCCD.
The app must use an internal ID as the primary key.
```

During import:

```text
If CCCD exists:
    use CCCD for matching.

If CCCD is empty:
    use STT inside the same workbook to link rows across sheets.

After import:
    all database relationships must use internal personnel ID.
```

If CCCD already exists in the database, the app must create a conflict review instead of overwriting data automatically.

---

## 10. Core Features

## 10.1 Personnel Management

The app supports:

- Create personnel record.
- Edit personnel record.
- View personnel detail.
- Soft delete personnel record.
- Restore soft-deleted record.
- Search.
- Filter.
- View record history through audit log.
- View data quality issues.

Personnel data groups:

- Personal information.
- Citizen ID / CCCD.
- Birth information.
- Gender.
- Ethnicity.
- Religion.
- Nationality.
- Education.
- Occupation.
- Addresses.
- Political profile.
- Military profile.
- Health profile.
- Family summary.
- Uniform size.
- Reserve-force summary.
- Registration history.
- Unit assignment history.
- Absence/movement/training history.

---

## 10.2 Official Template Import

The app must import official Excel workbooks.

Flow:

```text
Select Excel file
→ Detect official template
→ Read sheets
→ Read multi-row headers
→ Map columns to canonical fields
→ Normalize values
→ Validate data
→ Link rows by CCCD or STT
→ Show preview
→ Create warnings/errors/conflicts
→ Ask user to resolve conflicts
→ Backup database
→ Commit import transaction
→ Write audit log
```

The import process must not write directly to business tables before validation.

It must use staging records such as:

```text
import_batch
import_row
data_quality_issue
import_conflict
```

---

## 10.3 Non-Official Excel Import

The app must support non-standard Excel files from commanders or other sources.

Example non-standard columns:

```text
Tên
Năm sinh
Địa chỉ
Hạng
Sức khỏe
Ghi chú
```

The app should:

```text
Read sheet preview
Use local AI to suggest column mapping
Show mapping to user
Allow user to correct mapping
Normalize and validate data
Import accepted records into staging
```

Column mapping must be user-confirmed before import.

---

## 10.4 Paste Table / Raw Text Assistant

The app must provide a screen where the user can paste raw text.

Supported sources:

```text
Copied Excel table
Copied Word text
Copied PDF text
OCR text from scanned paper
Manual notes
Chat/message text
```

The local AI assistant extracts candidate personnel records from the raw text.

The app must then:

```text
Validate the AI JSON output
Normalize deterministic fields
Create data quality warnings
Show preview table
Ask user to accept/edit/reject each row
Import accepted rows into staging
```

AI extraction must never write directly to the final database.

---

## 10.5 Auto-Normalization

The app must automatically normalize common dirty data.

Examples:

```text
" 079 123 456 789 " → "079123456789"
"05-01-1989"        → "1989-01-05"
"05/01/1989"        → "1989-01-05"
"1989"              → YEAR_ONLY date of birth
"08 - 2009"         → "2009-08"
"nam"               → "Nam" + matching gender code
"kinh"              → "Kinh" + matching ethnicity code
```

All automatic normalization should be visible during review when it changes the original value.

---

## 10.6 Lookup and Code Autofill

The template contains many name/code pairs.

Examples:

```text
Dân tộc / Mã dân tộc
Tôn giáo / Mã tôn giáo
Quốc tịch / Mã quốc tịch
Giới tính / Mã giới tính
Cấp bậc / Mã cấp bậc
Chức vụ / Mã chức vụ
Đơn vị DBĐV / Mã đơn vị DBĐV
```

The app must use deterministic lookup tables first.

If deterministic lookup is uncertain, the local AI assistant may suggest possible matches.

AI suggestions must be validated against `lookup_item`.

The app must not invent unknown official codes.

---

## 10.7 Data Quality Scanner

The app must scan for common issues:

```text
Missing CCCD
Invalid CCCD
Duplicate CCCD
Missing date of birth
Invalid date format
Missing full name
Missing required template field
Invalid lookup code
Missing administrative unit code
Name/code mismatch
Possible duplicate person
AI low confidence extraction
```

The app must provide a Vietnamese screen:

```text
Dữ liệu cần rà soát
```

Users can:

- Filter by issue type.
- Open related personnel record.
- Fix data.
- Mark issue as resolved.
- Export issue report.
- Generate AI-assisted Vietnamese report draft.

---

## 10.8 Conflict Review

When import data conflicts with existing data, the app must show a diff-style comparison.

Example:

```text
Field | Current database value | Incoming file value
```

Minimum v1 actions:

```text
Keep current database value
Update from imported file
Skip imported row
```

Future version:

```text
Merge field by field
```

Local AI may generate a Vietnamese explanation, but the user must make the final decision.

The AI must not resolve conflicts automatically.

---

## 10.9 Official Template Export

The app must export data back to the official Excel template.

Export options:

```text
Export all records
Export filtered records
Export records with data quality issues
Export selected records
```

Export must preserve official workbook structure.

---

## 10.10 AI-Assisted Vietnamese Report Draft

The app should generate draft reports in Vietnamese for user review.

Example report:

```text
Báo cáo rà soát dữ liệu đợt 2:

- 143 hồ sơ thiếu CCCD.
- 12 hồ sơ thiếu ngày sinh.
- 5 hồ sơ có ngày tháng sai định dạng.
- 3 hồ sơ có khả năng trùng thông tin.
- 8 hồ sơ thiếu mã địa danh hành chính.

Đề nghị chỉ huy/cấp trên bổ sung các thông tin còn thiếu để hoàn thiện template theo mẫu quy định.
```

The user can edit before exporting/copying.

---

## 11. Local AI Assistant

## 11.1 Purpose

The local AI assistant is used to reduce manual office work.

It helps with:

- Raw text extraction.
- Non-official Excel column mapping.
- Lookup/code suggestions.
- Data quality explanation.
- Conflict review explanation.
- Vietnamese report drafting.
- Natural-language search/filter conversion.

It is not a replacement for deterministic validation.

---

## 11.2 Safety and Privacy Rules

AI must be offline-only.

Rules:

```text
No cloud AI API for real personnel data.
No personal data may be sent to external services.
AI output must be treated as suggestion only.
User approval is required before database changes.
Validation must be deterministic and code-based.
AI output must follow strict JSON schemas where possible.
AI confidence must be shown when relevant.
Low-confidence AI output must create data quality warnings.
```

The local AI assistant is allowed to be disabled.

---

## 11.3 Local LLM Provider

The app should support pluggable local LLM providers.

Recommended providers:

```text
Ollama
llama.cpp
Mock provider for tests
```

Provider settings:

```text
AI enabled
Provider
Model name
Temperature
Context length
```

Recommended generation settings for extraction:

```text
temperature: 0.0 - 0.2
JSON-only output
schema validation enabled
```

The app must not hardcode one model.

---

## 11.4 Recommended AI Tasks for v1

V1 should prioritize:

```text
AI raw text extraction
AI column mapping for messy Excel
AI data quality explanation
AI conflict review explanation
AI Vietnamese report drafting
```

V1 should not prioritize:

```text
Full chatbot over the entire database
Autonomous database editing
OCR image recognition
Voice input
```

---

## 11.5 Natural Language Search

The app may allow Vietnamese natural-language filters.

Example:

```text
Tìm những người thiếu CCCD ở phường X
```

AI converts this into structured filter JSON:

```json
{
  "missing_citizen_id": true,
  "ward_name": "phường X"
}
```

The app must execute the query using deterministic code.

The LLM must not directly query the database.

---

## 12. Architecture

Recommended solution structure:

```text
src/
├── ReserveForce.Domain
├── ReserveForce.Application
├── ReserveForce.Infrastructure
├── ReserveForce.Desktop
├── ReserveForce.AI
└── ReserveForce.Tests
```

### 12.1 Domain

Contains:

```text
Entities
Value Objects
Enums
Business rules
```

### 12.2 Application

Contains use cases:

```text
CreateQuanNhanUseCase
UpdateQuanNhanUseCase
SearchQuanNhanQuery
ImportOfficialTemplateUseCase
ImportNonOfficialExcelUseCase
ExtractRecordsFromRawTextUseCase
ValidateImportBatchUseCase
ResolveImportConflictUseCase
ExportOfficialTemplateUseCase
RunDataQualityScanUseCase
DraftDataQualityReportUseCase
CreateBackupUseCase
RestoreBackupUseCase
```

### 12.3 Infrastructure

Contains:

```text
EF Core DbContext
SQLite/SQLCipher configuration
Repository implementations
ClosedXML/OpenXML Excel parser
Official template exporter
Backup service
Password service
Audit service
Local LLM provider adapters
```

### 12.4 Desktop

Contains:

```text
Avalonia Views
ViewModels
Navigation
Dialogs
Import preview UI
Column mapping UI
Raw text extraction UI
Conflict review UI
Data quality dashboard
Settings screen
```

### 12.5 AI

Contains:

```text
AI task interfaces
Prompt templates
JSON schema validation
Ollama adapter
llama.cpp adapter
Mock adapter
AI response parsers
AI safety guards
```

---

## 13. Suggested AI Interfaces

```csharp
public interface ILocalLlmService
{
    Task<LlmJsonResult<T>> GenerateJsonAsync<T>(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IAiExtractionService
{
    Task<AiExtractionBatchResult> ExtractRecordsFromRawTextAsync(
        string rawText,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IAiColumnMappingService
{
    Task<AiColumnMappingResult> SuggestColumnMappingAsync(
        ExcelSheetPreview preview,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IAiLookupSuggestionService
{
    Task<AiLookupSuggestionResult> SuggestLookupCodesAsync(
        AiLookupRequest request,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IAiConflictReviewService
{
    Task<AiConflictSuggestion> SuggestConflictResolutionAsync(
        ImportConflictContext context,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IAiReportDraftService
{
    Task<string> DraftDataQualityReportAsync(
        DataQualityReportContext context,
        CancellationToken cancellationToken);
}
```

---

## 14. Security Requirements

- Database encrypted at rest with SQLCipher.
- DB key derived from user password or secure local key strategy.
- Password hashed with BCrypt or stronger.
- Auto-lock after configurable inactivity.
- No hardcoded secrets.
- No cloud sync.
- No cloud AI for real data.
- Backup files encrypted.
- Audit log for critical operations.
- No real data in GitHub/demo.
- Demo screenshots must use fake data.

---

## 15. Backup / Restore

The app must support:

- Manual backup.
- Backup before large import.
- Backup before restore.
- Encrypted backup file.
- Restore confirmation.
- Restore audit log.
- Backup history.

Recommended backup file extension:

```text
.rfbackup
```

---

## 16. Audit Log

Audit should record:

- Login success/failure.
- Create/update/delete personnel record.
- Import started/validated/committed/cancelled.
- Conflict resolved.
- Export official template.
- Backup created.
- Database restored.
- Password changed.
- AI task started/completed.
- AI suggestion accepted/rejected.

Audit log should be append-only at the application level.

A hash-chain can be used:

```text
previous_hash
entry_hash
```

---

## 17. Validation Policy

Validation levels:

```text
ERROR
WARNING
INFO
```

### 17.1 ERROR

Examples:

```text
Missing full name
CCCD duplicate inside the same import file
Official template structure invalid
Sheet row cannot be linked to any personnel record
JSON schema validation failed for AI output
```

### 17.2 WARNING

Examples:

```text
Missing CCCD
Missing date of birth
Year-only date of birth
Invalid date raw value retained
Missing required field from template
Low-confidence AI extraction
Possible duplicate person
```

### 17.3 INFO

Examples:

```text
Optional field empty
Value normalized automatically
Blank row skipped
```

---

## 18. Performance Requirements

Target dataset:

```text
1,000 - 10,000 personnel records
```

Performance:

```text
Search/filter response: under 1 second for normal queries.
Import preview: responsive for official workbook size.
AI tasks: may run asynchronously with progress indicator.
```

The app must never freeze the UI during import/export/AI tasks.

---

## 19. Technology Stack

| Component | Technology |
|---|---|
| Language | C# |
| Runtime | .NET 8 |
| UI | Avalonia UI |
| Pattern | MVVM |
| MVVM helper | CommunityToolkit.Mvvm |
| Database | SQLite + SQLCipher |
| ORM | EF Core |
| Excel | ClosedXML / OpenXML |
| Local AI | Ollama / llama.cpp adapter |
| Password hash | BCrypt.Net |
| Testing | xUnit |
| UI testing | Avalonia.Headless optional |
| CI | GitHub Actions |
| Target OS | Windows |
| Dev OS | Ubuntu Linux |

---

## 20. Roadmap

## Phase 1 — Official Template Foundation

- Analyze official Excel template.
- Define canonical fields.
- Build template detector.
- Build column mapping.
- Export fake records to official template.
- Validate exported workbook structure.

## Phase 2 — Database Foundation

- Setup solution structure.
- Configure SQLite/SQLCipher.
- Create EF Core migrations.
- Seed lookup data.
- Add fake demo data.

## Phase 3 — CRUD and Search

- Personnel list.
- Personnel detail.
- Create/edit/soft delete.
- Search/filter.
- Vietnamese UI forms.

## Phase 4 — Data Quality Engine

- CCCD validation.
- Date normalization.
- Lookup validation.
- Missing field detection.
- Data quality dashboard.

## Phase 5 — Official Template Import

- Import official workbook.
- Link sheets by CCCD or STT.
- Preview import.
- Create data quality issues.
- Commit import with transaction.

## Phase 6 — Local AI Integration

- Add local AI provider abstraction.
- Add Ollama adapter.
- Add mock provider for tests.
- Add JSON schema validation.
- Add AI task tracking.

## Phase 7 — AI Raw Text and Messy Excel Automation

- Paste raw text extraction.
- Non-official Excel column mapping.
- AI lookup suggestions.
- AI extraction review UI.

## Phase 8 — Conflict Review

- Diff-style conflict UI.
- AI conflict explanation.
- User resolution workflow.
- Audit conflict decisions.

## Phase 9 — Official Export and Reports

- Export official template.
- Export filtered records.
- Export data quality issues.
- AI-assisted Vietnamese report draft.

## Phase 10 — Backup, Audit, Hardening

- Encrypted backup.
- Restore.
- Auto-lock.
- Audit hash-chain.
- Windows packaging.
- Documentation.

## Phase 11 — Optional OCR

- OCR text extraction from scanned images.
- Image preprocessing.
- OCR confidence review.
- AI cleanup of OCR text.

OCR is optional and should not block v1.

---

## 21. Acceptance Criteria for v1

The v1 app is acceptable when:

- The app runs offline on Windows.
- UI is Vietnamese.
- Database is encrypted.
- User can log in.
- User can create/edit/search personnel records.
- Official template can be imported.
- Official template can be exported.
- CCCD may be empty.
- CCCD is unique when present.
- STT links sheets during import when CCCD is empty.
- Missing date of birth creates a warning.
- Data quality dashboard works.
- Non-official Excel column mapping can be AI-assisted.
- Raw text can be extracted into candidate records by local AI.
- AI output requires user review.
- Conflict review works for existing CCCD.
- AI can draft Vietnamese data quality report.
- Backup is created before large import.
- Audit log records major actions.
- No cloud AI API is used for real data.

---

## 22. Portfolio / GitHub Rules

When publishing the project:

- Do not commit real personnel data.
- Do not commit real official data files containing sensitive information.
- Use fake demo data only.
- Screenshots must use fake data.
- The public README should describe the domain generically.
- Emphasize:
  - Offline-first.
  - Vietnamese desktop UI.
  - Local AI assistant.
  - Official Excel template automation.
  - Encrypted database.
  - Data quality scanner.
  - Conflict review.
  - Backup/restore.
