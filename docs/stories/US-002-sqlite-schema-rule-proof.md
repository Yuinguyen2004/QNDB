# US-002 SQLite Schema Rule Proof

## Status

implemented

## Lane

normal

## Product Contract

The data layer proves the core personnel identity rule: `quan_nhan.id` is the primary key, CCCD is optional, and non-empty normalized CCCD is unique.

## Relevant Product Docs

- `DB_SCHEMA_v0.2.md`
- `SPEC_v0.3.md`

## Acceptance Criteria

- `quan_nhan` primary key is `id`.
- `citizen_id_normalized` may be null.
- Multiple records with null `citizen_id_normalized` can be inserted.
- Duplicate non-null `citizen_id_normalized` is rejected by SQLite.
- CCCD normalization strips whitespace and stores empty input as null.

## Design Notes

- Commands: `dotnet test ReserveForce.sln`.
- Queries: none.
- API: `ReserveForceDbContext`, `QuanNhan`.
- Tables: minimal `quan_nhan` only.
- Domain rules: CCCD is not a primary key; internal ID owns relationships.
- UI surfaces: none.

## Validation

When updating durable proof status, use numeric booleans:
`scripts/bin/harness-cli story update --id US-002 --unit 1 --integration 1 --e2e 0 --platform 0`.

| Layer | Expected proof |
| --- | --- |
| Unit | CCCD normalization helper tests. |
| Integration | SQLite `EnsureCreated` tests for PK and partial unique index. |
| E2E | Not in scope. |
| Platform | Not in scope. |
| Release | Not required before app database lifecycle exists. |

## Harness Delta

None expected.

## Evidence

- `dotnet test ReserveForce.sln` passed 17 tests, including SQLite schema proof for internal `id` primary key, nullable CCCD, duplicate non-null CCCD rejection, partial unique index SQL, and CCCD normalization.
- `scripts/bin/harness-cli story verify US-002` passed with `dotnet test ReserveForce.sln`.
