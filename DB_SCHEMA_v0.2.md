> Historical schema design input. The implemented schema is version 3; see
> [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) and
> [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for current authority. This file
> is preserved as v0.2 design history.

# DB_SCHEMA.md — ReserveForce Manager v0.2

## 1. Purpose

This document defines the database schema for **ReserveForce Manager**, an offline desktop application for managing reserve-force personnel records and automating the transformation of messy personnel data into the official Excel template issued by the higher command.

The schema is designed for:

- SQLite + SQLCipher.
- EF Core.
- Offline-first operation.
- Official Excel template import/export.
- Data quality validation.
- Conflict review.
- Local AI-assisted data extraction and automation.
- Vietnamese user-facing workflow.

---

## 2. Core Design Rules

### 2.1 Identity

The application must not use citizen ID / CCCD as the primary key.

Each personnel record uses an internal app-generated ID:

```sql
id TEXT PRIMARY KEY
```

Recommended ID format:

```text
UUID v7 or ULID
```

### 2.2 Citizen ID / CCCD

CCCD business rules:

```text
CCCD may be empty.
If CCCD exists, it must contain exactly 12 numeric characters.
If CCCD exists, it must be unique.
CCCD must not be used as the primary key.
```

Database pattern:

```sql
citizen_id TEXT NULL,
citizen_id_normalized TEXT NULL
```

Unique partial index:

```sql
CREATE UNIQUE INDEX idx_quan_nhan_citizen_id_unique_when_present
ON quan_nhan(citizen_id_normalized)
WHERE citizen_id_normalized IS NOT NULL AND citizen_id_normalized <> '';
```

### 2.3 Excel STT

`STT` from the official Excel template is not a permanent business key.

During import:

```text
If CCCD exists:
    match by CCCD.

If CCCD is empty:
    link rows across sheets by STT within the same import workbook.

After import:
    all relationships must use quan_nhan.id.
```

### 2.4 Dates

Dates are stored as text in ISO-compatible format.

Full date:

```text
yyyy-MM-dd
```

Month/year:

```text
yyyy-MM
```

Many fields must keep raw input because real-world data may be incomplete or malformed.

Recommended pattern:

```sql
some_date TEXT NULL,
some_date_raw TEXT NULL,
some_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN'
```

Allowed precision values:

```text
FULL_DATE
MONTH_YEAR
YEAR_ONLY
RAW_INVALID
UNKNOWN
```

### 2.5 User-facing language

The codebase, database field names, and technical documentation use English.

However, the application UI, labels, validation messages, AI explanations, and reports must be in **Vietnamese**, because the target users are local ward commanders and ward-level officers.

---

## 3. Core Tables

## 3.1 `quan_nhan`

Main personnel table.

```sql
CREATE TABLE quan_nhan (
    id TEXT PRIMARY KEY,

    local_profile_code TEXT NOT NULL UNIQUE,

    citizen_id TEXT NULL,
    citizen_id_normalized TEXT NULL,

    reserve_grade_name TEXT NULL,
    reserve_grade_code TEXT NULL,

    full_name TEXT NOT NULL,
    full_name_normalized TEXT NOT NULL,
    other_name TEXT NULL,

    date_of_birth TEXT NULL,
    date_of_birth_year INTEGER NULL,
    date_of_birth_raw TEXT NULL,
    date_of_birth_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    gender_name TEXT NULL,
    gender_code TEXT NULL,

    cccd_issue_date TEXT NULL,
    cccd_issue_date_raw TEXT NULL,
    cccd_issue_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    cccd_issue_place TEXT NULL,

    cccd_expiry_date TEXT NULL,
    cccd_expiry_date_raw TEXT NULL,
    cccd_expiry_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    ethnicity_name TEXT NULL,
    ethnicity_code TEXT NULL,

    religion_name TEXT NULL,
    religion_code TEXT NULL,

    nationality_name TEXT NULL,
    nationality_code TEXT NULL,

    education_level_name TEXT NULL,
    education_level_code TEXT NULL,

    occupation_name TEXT NULL,
    occupation_code TEXT NULL,
    current_workplace TEXT NULL,

    height_m REAL NULL,
    identifying_marks TEXT NULL,

    social_insurance_start_month TEXT NULL,
    social_insurance_start_month_raw TEXT NULL,

    reserve_discharge_date TEXT NULL,
    reserve_discharge_date_raw TEXT NULL,
    reserve_discharge_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    data_quality_status TEXT NOT NULL DEFAULT 'NORMAL',
    status TEXT NOT NULL DEFAULT 'ACTIVE',

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TEXT NULL
);
```

Indexes:

```sql
CREATE UNIQUE INDEX idx_quan_nhan_citizen_id_unique_when_present
ON quan_nhan(citizen_id_normalized)
WHERE citizen_id_normalized IS NOT NULL AND citizen_id_normalized <> '';

CREATE INDEX idx_quan_nhan_full_name_normalized
ON quan_nhan(full_name_normalized);

CREATE INDEX idx_quan_nhan_name_dob_gender
ON quan_nhan(full_name_normalized, date_of_birth_year, gender_code);

CREATE INDEX idx_quan_nhan_reserve_grade
ON quan_nhan(reserve_grade_code);

CREATE INDEX idx_quan_nhan_quality_status
ON quan_nhan(data_quality_status);

CREATE INDEX idx_quan_nhan_status
ON quan_nhan(status);
```

`status` values:

```text
ACTIVE
SOFT_DELETED
ARCHIVED
```

`data_quality_status` values:

```text
NORMAL
NEED_REVIEW
HAS_WARNING
HAS_ERROR
```

---

## 3.2 `quan_nhan_address`

Stores all address groups from the official template.

```sql
CREATE TABLE quan_nhan_address (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    address_type TEXT NOT NULL,

    province_name TEXT NULL,
    ward_name TEXT NULL,
    admin_code TEXT NULL,
    detail TEXT NULL,
    full_text TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

`address_type` values:

```text
HOMETOWN
BIRTH_REGISTRATION
PERMANENT_RESIDENCE
CURRENT_RESIDENCE
TEMPORARY_RESIDENCE
RESERVE_REGISTRATION_LOCALITY
LOCAL_AREA
```

Indexes:

```sql
CREATE INDEX idx_quan_nhan_address_person_type
ON quan_nhan_address(quan_nhan_id, address_type);

CREATE INDEX idx_quan_nhan_address_admin_code
ON quan_nhan_address(admin_code);
```

---

## 3.3 `quan_nhan_political_profile`

```sql
CREATE TABLE quan_nhan_political_profile (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL UNIQUE,

    party_join_date TEXT NULL,
    party_join_date_raw TEXT NULL,
    party_join_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    party_official_date TEXT NULL,
    party_official_date_raw TEXT NULL,
    party_official_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    youth_union_join_date TEXT NULL,
    youth_union_join_date_raw TEXT NULL,
    youth_union_join_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 3.4 `quan_nhan_military_profile`

```sql
CREATE TABLE quan_nhan_military_profile (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL UNIQUE,

    enlistment_month TEXT NULL,
    enlistment_month_raw TEXT NULL,

    discharge_month TEXT NULL,
    discharge_month_raw TEXT NULL,

    rank_before_discharge_name TEXT NULL,
    rank_before_discharge_code TEXT NULL,

    position_before_discharge_name TEXT NULL,
    position_before_discharge_code TEXT NULL,

    unit_before_discharge TEXT NULL,

    military_card_number TEXT NULL,

    technical_specialty_name TEXT NULL,
    technical_specialty_code TEXT NULL,

    technical_level_name TEXT NULL,
    technical_level_code TEXT NULL,

    trained_occupation_name TEXT NULL,
    trained_occupation_code TEXT NULL,

    personal_weapon TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 3.5 `quan_nhan_health_profile`

```sql
CREATE TABLE quan_nhan_health_profile (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL UNIQUE,

    health_type_name TEXT NULL,
    health_type_code TEXT NULL,

    blood_type_name TEXT NULL,
    blood_type_code TEXT NULL,

    medical_note TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 3.6 `quan_nhan_family_summary`

```sql
CREATE TABLE quan_nhan_family_summary (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL UNIQUE,

    marital_status_name TEXT NULL,
    marital_status_code TEXT NULL,

    number_of_children INTEGER NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 3.7 `quan_nhan_uniform_size`

```sql
CREATE TABLE quan_nhan_uniform_size (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL UNIQUE,

    clothing_size_name TEXT NULL,
    clothing_size_code TEXT NULL,

    hat_size_name TEXT NULL,
    hat_size_code TEXT NULL,

    shoe_size_name TEXT NULL,
    shoe_size_code TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 3.8 `quan_nhan_reserve_summary`

Stores current reserve-force assignment summary fields from the official general-information sheet.

```sql
CREATE TABLE quan_nhan_reserve_summary (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL UNIQUE,

    reserve_unit_name TEXT NULL,
    reserve_unit_code TEXT NULL,

    registration_type_name TEXT NULL,
    registration_type_code TEXT NULL,

    mobilization_condition_name TEXT NULL,
    mobilization_condition_code TEXT NULL,

    object_classification_name TEXT NULL,
    object_classification_code TEXT NULL,

    local_area_name TEXT NULL,
    local_area_code TEXT NULL,

    summary_extract_date TEXT NULL,
    summary_extract_date_raw TEXT NULL,
    summary_extract_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    summary_source_document TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

# 4. Official Template Business Tables

These tables correspond to the official workbook sheets.

## 4.1 `than_nhan`

Corresponds to sheet `2.Thông tin thân nhân`.

```sql
CREATE TABLE than_nhan (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    relationship_name TEXT NULL,
    relationship_code TEXT NULL,

    full_name TEXT NULL,

    birth_year INTEGER NULL,
    birth_year_raw TEXT NULL,

    status_name TEXT NULL,
    status_code TEXT NULL,

    occupation_name TEXT NULL,
    occupation_code TEXT NULL,

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 4.2 `qndb_card_issue_history`

Corresponds to sheet `3.Quá trình cấp thẻ định danh`.

```sql
CREATE TABLE qndb_card_issue_history (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    issue_type_name TEXT NULL,
    issue_type_code TEXT NULL,

    issue_date TEXT NULL,
    issue_date_raw TEXT NULL,
    issue_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    note TEXT NULL,

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 4.3 `reserve_registration`

Corresponds to sheet `4.Thông tin đăng ký ngạch dự bị`.

```sql
CREATE TABLE reserve_registration (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    registration_date TEXT NULL,
    registration_date_raw TEXT NULL,
    registration_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    end_date TEXT NULL,
    end_date_raw TEXT NULL,
    end_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    reserve_grade_name TEXT NULL,
    reserve_grade_code TEXT NULL,

    certificate_number TEXT NULL,

    locality_province_name TEXT NULL,
    locality_ward_name TEXT NULL,
    locality_admin_code TEXT NULL,

    professional_military_name TEXT NULL,
    professional_military_code TEXT NULL,

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

Indexes:

```sql
CREATE INDEX idx_reserve_registration_person
ON reserve_registration(quan_nhan_id);

CREATE INDEX idx_reserve_registration_locality
ON reserve_registration(locality_admin_code);
```

---

## 4.4 `reserve_unit_assignment`

Corresponds to sheet `5.Thông tin sắp xếp đơn vị DBĐV`.

```sql
CREATE TABLE reserve_unit_assignment (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    rank_name TEXT NULL,
    rank_code TEXT NULL,

    position_name TEXT NULL,
    position_code TEXT NULL,

    reserve_unit_name TEXT NULL,
    reserve_unit_code TEXT NULL,

    allowance_type_name TEXT NULL,
    allowance_type_code TEXT NULL,
    allowance_amount INTEGER NULL,

    decision_number TEXT NULL,

    decision_date TEXT NULL,
    decision_date_raw TEXT NULL,
    decision_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    end_date TEXT NULL,
    end_date_raw TEXT NULL,
    end_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    decision_authority TEXT NULL,

    dismissal_date TEXT NULL,
    dismissal_date_raw TEXT NULL,
    dismissal_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    professional_military_type_name TEXT NULL,
    professional_military_type_code TEXT NULL,

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

Indexes:

```sql
CREATE INDEX idx_reserve_unit_assignment_person
ON reserve_unit_assignment(quan_nhan_id);

CREATE INDEX idx_reserve_unit_assignment_unit
ON reserve_unit_assignment(reserve_unit_code);
```

---

## 4.5 `personnel_change`

Corresponds to sheet `6.Thông tin tăng giảm`.

```sql
CREATE TABLE personnel_change (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    change_type_name TEXT NULL,
    change_type_code TEXT NULL,

    reason_name TEXT NULL,
    reason_code TEXT NULL,

    locality_province_name TEXT NULL,
    locality_ward_name TEXT NULL,
    locality_admin_code TEXT NULL,

    decision_number TEXT NULL,

    decision_date TEXT NULL,
    decision_date_raw TEXT NULL,
    decision_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 4.6 `absence_registration`

Corresponds to sheet `7.Thông tin đăng ký vắng mặt`.

```sql
CREATE TABLE absence_registration (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    from_month TEXT NULL,
    from_month_raw TEXT NULL,

    to_month TEXT NULL,
    to_month_raw TEXT NULL,

    absence_reason_name TEXT NULL,
    absence_reason_code TEXT NULL,

    decision_number TEXT NULL,

    decision_date TEXT NULL,
    decision_date_raw TEXT NULL,
    decision_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 4.7 `movement_registration`

Corresponds to sheet `8.Thông tin đăng ký di chuyển`.

```sql
CREATE TABLE movement_registration (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    movement_date TEXT NULL,
    movement_date_raw TEXT NULL,
    movement_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    destination_province_name TEXT NULL,
    destination_ward_name TEXT NULL,
    destination_admin_code TEXT NULL,

    movement_reason_name TEXT NULL,
    movement_reason_code TEXT NULL,

    decision_number TEXT NULL,

    decision_date TEXT NULL,
    decision_date_raw TEXT NULL,
    decision_date_precision TEXT NOT NULL DEFAULT 'UNKNOWN',

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

## 4.8 `training_record`

Corresponds to sheet `9.Quá trình huấn luyện ngạch DB`.

```sql
CREATE TABLE training_record (
    id TEXT PRIMARY KEY,
    quan_nhan_id TEXT NOT NULL,

    from_month TEXT NULL,
    from_month_raw TEXT NULL,

    to_month TEXT NULL,
    to_month_raw TEXT NULL,

    number_of_days INTEGER NULL,

    reserve_unit_name TEXT NULL,
    reserve_unit_code TEXT NULL,

    training_type_name TEXT NULL,
    training_type_code TEXT NULL,

    result_name TEXT NULL,
    result_code TEXT NULL,

    source_import_batch_id TEXT NULL,
    source_row_number INTEGER NULL,
    source_stt TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id)
);
```

---

# 5. Lookup Tables

## 5.1 `lookup_item`

Stores values from `DuLieuThamChieu`, `DataSelect`, and app-managed lookup categories.

```sql
CREATE TABLE lookup_item (
    id TEXT PRIMARY KEY,

    category TEXT NOT NULL,
    code TEXT NOT NULL,
    name TEXT NOT NULL,

    parent_code TEXT NULL,
    extra_json TEXT NULL,

    is_active INTEGER NOT NULL DEFAULT 1,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    UNIQUE(category, code)
);
```

Example categories:

```text
GENDER
ETHNICITY
RELIGION
NATIONALITY
EDUCATION_LEVEL
OCCUPATION
MILITARY_RANK
MILITARY_POSITION
RESERVE_GRADE
HEALTH_TYPE
BLOOD_TYPE
MARITAL_STATUS
REGISTRATION_TYPE
MOBILIZATION_CONDITION
OBJECT_CLASSIFICATION
UNIFORM_CLOTHING
UNIFORM_HAT
UNIFORM_SHOE
ADMINISTRATIVE_UNIT
RESERVE_UNIT
TRAINING_TYPE
TRAINING_RESULT
ABSENCE_REASON
MOVEMENT_REASON
CHANGE_TYPE
CHANGE_REASON
```

Indexes:

```sql
CREATE INDEX idx_lookup_item_category
ON lookup_item(category);

CREATE INDEX idx_lookup_item_name
ON lookup_item(name);
```

---

# 6. Official Excel Template Tables

## 6.1 `excel_template`

```sql
CREATE TABLE excel_template (
    id TEXT PRIMARY KEY,

    template_name TEXT NOT NULL,
    template_version TEXT NULL,
    template_hash TEXT NULL,

    sheet_count INTEGER NOT NULL,

    is_active INTEGER NOT NULL DEFAULT 1,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
```

---

## 6.2 `excel_column_mapping`

```sql
CREATE TABLE excel_column_mapping (
    id TEXT PRIMARY KEY,

    template_id TEXT NOT NULL,

    sheet_name TEXT NOT NULL,
    column_index INTEGER NOT NULL,
    header_row_1 TEXT NULL,
    header_row_2 TEXT NULL,

    canonical_field TEXT NOT NULL,
    target_table TEXT NOT NULL,
    target_column TEXT NULL,

    is_required_by_template INTEGER NOT NULL DEFAULT 0,
    data_type TEXT NOT NULL DEFAULT 'TEXT',

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,

    FOREIGN KEY (template_id) REFERENCES excel_template(id),

    UNIQUE(template_id, sheet_name, column_index)
);
```

`data_type` values:

```text
TEXT
INTEGER
DECIMAL
DATE
MONTH_YEAR
YEAR
LOOKUP_CODE
LOOKUP_NAME
```

---

# 7. Import / Export Tables

## 7.1 `import_batch`

```sql
CREATE TABLE import_batch (
    id TEXT PRIMARY KEY,

    template_id TEXT NULL,

    file_name TEXT NOT NULL,
    file_hash TEXT NULL,

    source_type TEXT NOT NULL DEFAULT 'OFFICIAL_TEMPLATE',
    import_mode TEXT NOT NULL,
    status TEXT NOT NULL,

    total_rows INTEGER NOT NULL DEFAULT 0,
    success_rows INTEGER NOT NULL DEFAULT 0,
    warning_rows INTEGER NOT NULL DEFAULT 0,
    error_rows INTEGER NOT NULL DEFAULT 0,
    conflict_rows INTEGER NOT NULL DEFAULT 0,
    skipped_rows INTEGER NOT NULL DEFAULT 0,

    started_at TEXT NOT NULL,
    finished_at TEXT NULL,

    note TEXT NULL,

    FOREIGN KEY (template_id) REFERENCES excel_template(id)
);
```

`source_type` values:

```text
OFFICIAL_TEMPLATE
NON_OFFICIAL_EXCEL
PASTED_TEXT
MANUAL_ENTRY
AI_EXTRACTION
```

`import_mode` values:

```text
NORMAL
STRICT
```

`status` values:

```text
PENDING
VALIDATING
WAITING_CONFLICT_REVIEW
IMPORTED
FAILED
CANCELLED
```

---

## 7.2 `import_row`

```sql
CREATE TABLE import_row (
    id TEXT PRIMARY KEY,

    import_batch_id TEXT NOT NULL,

    sheet_name TEXT NOT NULL,
    row_number INTEGER NOT NULL,
    stt TEXT NULL,

    citizen_id_raw TEXT NULL,
    citizen_id_normalized TEXT NULL,

    matched_quan_nhan_id TEXT NULL,
    match_method TEXT NULL,

    action TEXT NOT NULL,

    raw_json TEXT NOT NULL,
    normalized_json TEXT NULL,
    validation_json TEXT NULL,

    created_at TEXT NOT NULL,

    FOREIGN KEY (import_batch_id) REFERENCES import_batch(id),
    FOREIGN KEY (matched_quan_nhan_id) REFERENCES quan_nhan(id)
);
```

`match_method` values:

```text
CITIZEN_ID_EXACT
IMPORT_STT
MANUAL_MATCH
AI_SUGGESTED_MATCH
NEW_RECORD
NONE
```

`action` values:

```text
CREATE
UPDATE
SKIP
CONFLICT
ERROR
WARNING_ONLY
```

Indexes:

```sql
CREATE INDEX idx_import_row_batch_sheet_row
ON import_row(import_batch_id, sheet_name, row_number);

CREATE INDEX idx_import_row_batch_stt
ON import_row(import_batch_id, stt);

CREATE INDEX idx_import_row_citizen_id
ON import_row(citizen_id_normalized);
```

---

## 7.3 `import_conflict`

```sql
CREATE TABLE import_conflict (
    id TEXT PRIMARY KEY,

    import_batch_id TEXT NOT NULL,
    import_row_id TEXT NOT NULL,

    existing_quan_nhan_id TEXT NOT NULL,

    conflict_type TEXT NOT NULL,
    status TEXT NOT NULL,

    resolved_action TEXT NULL,
    resolved_at TEXT NULL,
    resolved_by_user_id TEXT NULL,

    ai_suggestion_id TEXT NULL,

    created_at TEXT NOT NULL,

    FOREIGN KEY (import_batch_id) REFERENCES import_batch(id),
    FOREIGN KEY (import_row_id) REFERENCES import_row(id),
    FOREIGN KEY (existing_quan_nhan_id) REFERENCES quan_nhan(id),
    FOREIGN KEY (resolved_by_user_id) REFERENCES app_user(id),
    FOREIGN KEY (ai_suggestion_id) REFERENCES ai_suggestion(id)
);
```

`conflict_type` values:

```text
CITIZEN_ID_EXISTS
DUPLICATE_IN_FILE
POSSIBLE_SAME_PERSON
```

`status` values:

```text
PENDING
RESOLVED
IGNORED
```

`resolved_action` values:

```text
KEEP_EXISTING
UPDATE_FROM_IMPORT
SKIP_IMPORT_ROW
MERGE_FIELDS
```

---

## 7.4 `import_conflict_field`

```sql
CREATE TABLE import_conflict_field (
    id TEXT PRIMARY KEY,

    import_conflict_id TEXT NOT NULL,

    field_name TEXT NOT NULL,
    display_name TEXT NOT NULL,

    existing_value TEXT NULL,
    incoming_value TEXT NULL,

    selected_value_source TEXT NULL,

    is_different INTEGER NOT NULL DEFAULT 0,
    is_sensitive INTEGER NOT NULL DEFAULT 0,

    FOREIGN KEY (import_conflict_id) REFERENCES import_conflict(id)
);
```

`selected_value_source` values:

```text
EXISTING
INCOMING
MANUAL
```

---

# 8. Data Quality Tables

## 8.1 `data_quality_issue`

```sql
CREATE TABLE data_quality_issue (
    id TEXT PRIMARY KEY,

    quan_nhan_id TEXT NULL,
    import_batch_id TEXT NULL,
    import_row_id TEXT NULL,
    ai_suggestion_id TEXT NULL,

    severity TEXT NOT NULL,
    issue_code TEXT NOT NULL,

    field_name TEXT NULL,
    message TEXT NOT NULL,

    status TEXT NOT NULL DEFAULT 'OPEN',

    resolved_at TEXT NULL,
    resolved_by_user_id TEXT NULL,
    resolution_note TEXT NULL,

    created_at TEXT NOT NULL,

    FOREIGN KEY (quan_nhan_id) REFERENCES quan_nhan(id),
    FOREIGN KEY (import_batch_id) REFERENCES import_batch(id),
    FOREIGN KEY (import_row_id) REFERENCES import_row(id),
    FOREIGN KEY (ai_suggestion_id) REFERENCES ai_suggestion(id),
    FOREIGN KEY (resolved_by_user_id) REFERENCES app_user(id)
);
```

`severity` values:

```text
ERROR
WARNING
INFO
```

`issue_code` values:

```text
MISSING_CCCD
INVALID_CCCD
DUPLICATE_CCCD
MISSING_DATE_OF_BIRTH
INVALID_DATE_FORMAT
MISSING_REQUIRED_TEMPLATE_FIELD
INVALID_LOOKUP_CODE
MISSING_FULL_NAME
POSSIBLE_DUPLICATE_PERSON
NEED_MANUAL_REVIEW
AI_LOW_CONFIDENCE
AI_SCHEMA_VALIDATION_FAILED
```

Indexes:

```sql
CREATE INDEX idx_data_quality_issue_person
ON data_quality_issue(quan_nhan_id);

CREATE INDEX idx_data_quality_issue_status
ON data_quality_issue(status);

CREATE INDEX idx_data_quality_issue_code
ON data_quality_issue(issue_code);
```

---

# 9. Local AI Tables

The local AI assistant is used to transform messy data into structured records, suggest column mappings, explain data quality issues, assist conflict review, and draft Vietnamese reports.

AI must be local-only. No cloud AI APIs are allowed for real personnel data.

---

## 9.1 `ai_task`

Stores each local AI operation.

```sql
CREATE TABLE ai_task (
    id TEXT PRIMARY KEY,

    task_type TEXT NOT NULL,
    status TEXT NOT NULL,

    provider TEXT NULL,
    model_name TEXT NULL,

    input_hash TEXT NULL,

    started_at TEXT NOT NULL,
    finished_at TEXT NULL,

    error_message TEXT NULL,

    created_by_user_id TEXT NULL,

    FOREIGN KEY (created_by_user_id) REFERENCES app_user(id)
);
```

`task_type` values:

```text
RAW_TEXT_EXTRACTION
COLUMN_MAPPING
LOOKUP_SUGGESTION
CONFLICT_REVIEW
REPORT_DRAFT
NATURAL_LANGUAGE_SEARCH
DATA_QUALITY_EXPLANATION
```

`status` values:

```text
PENDING
RUNNING
SUCCEEDED
FAILED
CANCELLED
```

---

## 9.2 `ai_suggestion`

Stores AI-generated suggestions that require user review.

```sql
CREATE TABLE ai_suggestion (
    id TEXT PRIMARY KEY,

    ai_task_id TEXT NOT NULL,

    suggestion_type TEXT NOT NULL,
    status TEXT NOT NULL,

    target_entity_type TEXT NULL,
    target_entity_id TEXT NULL,

    confidence REAL NULL,

    suggestion_json TEXT NOT NULL,
    user_decision TEXT NULL,

    decided_at TEXT NULL,
    decided_by_user_id TEXT NULL,

    created_at TEXT NOT NULL,

    FOREIGN KEY (ai_task_id) REFERENCES ai_task(id),
    FOREIGN KEY (decided_by_user_id) REFERENCES app_user(id)
);
```

`suggestion_type` values:

```text
EXTRACTED_RECORDS
COLUMN_MAPPING
LOOKUP_CODE_FILL
CONFLICT_RESOLUTION
REPORT_DRAFT
SEARCH_FILTER
DATA_FIX
```

`status` values:

```text
PENDING_REVIEW
ACCEPTED
REJECTED
PARTIALLY_ACCEPTED
EXPIRED
```

`user_decision` values:

```text
ACCEPT
REJECT
PARTIAL_ACCEPT
```

---

## 9.3 `ai_prompt_template`

Stores prompt templates and expected JSON schemas.

```sql
CREATE TABLE ai_prompt_template (
    id TEXT PRIMARY KEY,

    name TEXT NOT NULL UNIQUE,
    task_type TEXT NOT NULL,

    system_prompt TEXT NOT NULL,
    user_prompt_template TEXT NOT NULL,

    output_schema_json TEXT NULL,

    version TEXT NOT NULL,
    is_active INTEGER NOT NULL DEFAULT 1,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
```

---

## 9.4 `ai_extraction_batch`

Stores a batch of records extracted from pasted text, non-official Excel, Word text, or PDF text.

```sql
CREATE TABLE ai_extraction_batch (
    id TEXT PRIMARY KEY,

    ai_task_id TEXT NOT NULL,
    import_batch_id TEXT NULL,

    source_type TEXT NOT NULL,
    source_name TEXT NULL,

    raw_text_hash TEXT NULL,

    total_detected_records INTEGER NOT NULL DEFAULT 0,
    accepted_records INTEGER NOT NULL DEFAULT 0,
    rejected_records INTEGER NOT NULL DEFAULT 0,

    created_at TEXT NOT NULL,

    FOREIGN KEY (ai_task_id) REFERENCES ai_task(id),
    FOREIGN KEY (import_batch_id) REFERENCES import_batch(id)
);
```

`source_type` values:

```text
PASTED_TEXT
NON_OFFICIAL_EXCEL
WORD_TEXT
PDF_TEXT
MANUAL_NOTE
```

---

## 9.5 `ai_extraction_record`

Stores individual records extracted by the local AI assistant.

```sql
CREATE TABLE ai_extraction_record (
    id TEXT PRIMARY KEY,

    ai_extraction_batch_id TEXT NOT NULL,

    row_number INTEGER NULL,

    extracted_json TEXT NOT NULL,
    normalized_json TEXT NULL,

    confidence REAL NULL,
    status TEXT NOT NULL,

    matched_quan_nhan_id TEXT NULL,

    created_at TEXT NOT NULL,

    FOREIGN KEY (ai_extraction_batch_id) REFERENCES ai_extraction_batch(id),
    FOREIGN KEY (matched_quan_nhan_id) REFERENCES quan_nhan(id)
);
```

`status` values:

```text
PENDING_REVIEW
ACCEPTED
REJECTED
NEEDS_EDIT
IMPORTED
```

---

# 10. App, Auth, Audit, Backup

## 10.1 `app_user`

```sql
CREATE TABLE app_user (
    id TEXT PRIMARY KEY,

    username TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,

    role TEXT NOT NULL DEFAULT 'ADMIN',

    failed_login_count INTEGER NOT NULL DEFAULT 0,
    locked_until TEXT NULL,

    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
```

---

## 10.2 `app_setting`

```sql
CREATE TABLE app_setting (
    key TEXT PRIMARY KEY,
    value TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
```

Recommended setting keys:

```text
ui_language
auto_lock_minutes
backup_reminder_enabled
backup_reminder_days
last_backup_at
ai_enabled
ai_provider
ai_model_name
ai_temperature
ai_context_length
```

`ui_language` must default to:

```text
vi-VN
```

---

## 10.3 `audit_log`

```sql
CREATE TABLE audit_log (
    id TEXT PRIMARY KEY,

    actor_user_id TEXT NULL,

    action TEXT NOT NULL,

    entity_type TEXT NOT NULL,
    entity_id TEXT NULL,

    summary TEXT NULL,
    changed_fields_json TEXT NULL,

    previous_hash TEXT NULL,
    entry_hash TEXT NULL,

    created_at TEXT NOT NULL,

    FOREIGN KEY (actor_user_id) REFERENCES app_user(id)
);
```

`action` values:

```text
LOGIN_SUCCESS
LOGIN_FAILED
LOGOUT
CREATE
UPDATE
SOFT_DELETE
RESTORE_RECORD
IMPORT_STARTED
IMPORT_VALIDATED
IMPORT_COMMITTED
IMPORT_CANCELLED
IMPORT_CONFLICT_RESOLVED
EXPORT_TEMPLATE
BACKUP_CREATED
RESTORE_DATABASE
PASSWORD_CHANGED
AI_TASK_STARTED
AI_TASK_COMPLETED
AI_SUGGESTION_ACCEPTED
AI_SUGGESTION_REJECTED
```

---

## 10.4 `backup_history`

```sql
CREATE TABLE backup_history (
    id TEXT PRIMARY KEY,

    backup_file_name TEXT NOT NULL,
    backup_file_path TEXT NULL,
    backup_file_hash TEXT NULL,

    backup_type TEXT NOT NULL,

    created_by_user_id TEXT NULL,
    created_at TEXT NOT NULL,

    note TEXT NULL,

    FOREIGN KEY (created_by_user_id) REFERENCES app_user(id)
);
```

`backup_type` values:

```text
MANUAL
BEFORE_IMPORT
BEFORE_RESTORE
SCHEDULED_REMINDER
```

---

# 11. EF Core Relationship Notes

Use one-to-one relationships:

```text
quan_nhan -> quan_nhan_political_profile
quan_nhan -> quan_nhan_military_profile
quan_nhan -> quan_nhan_health_profile
quan_nhan -> quan_nhan_family_summary
quan_nhan -> quan_nhan_uniform_size
quan_nhan -> quan_nhan_reserve_summary
```

Use one-to-many relationships:

```text
quan_nhan -> quan_nhan_address
quan_nhan -> than_nhan
quan_nhan -> qndb_card_issue_history
quan_nhan -> reserve_registration
quan_nhan -> reserve_unit_assignment
quan_nhan -> personnel_change
quan_nhan -> absence_registration
quan_nhan -> movement_registration
quan_nhan -> training_record
quan_nhan -> data_quality_issue
```

Do not use cascade delete for important business data.

Soft delete personnel records through:

```sql
quan_nhan.deleted_at
```

---

# 12. Query-Oriented Views

Optional SQLite views may be added later for UI performance.

Recommended logical views:

```text
v_quan_nhan_list
v_data_quality_dashboard
v_import_conflict_review
v_ai_pending_suggestions
```

These can be implemented as EF Core query types or raw SQL views after the first migration is stable.
