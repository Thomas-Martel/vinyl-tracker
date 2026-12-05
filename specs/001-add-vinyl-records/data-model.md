# Data Model: Add and View Vinyl Records

**Feature**: [spec.md](spec.md) | **Research**: [research.md](research.md) | **Date**: 2026-12-03

## Entity: Record (Domain)

One physical vinyl record owned by the collector. Created once; this feature has no edit or
delete, so there are no state transitions.

| Field | Type | Required | Rules | Spec |
|-------|------|----------|-------|------|
| `Id` | GUID (version 7) | yes (generated) | Assigned on creation; never supplied by the client | FR-009 |
| `Artist` | text | yes | Trimmed; not empty after trimming; ≤ 200 characters | FR-002, FR-006, FR-008 |
| `Title` | text | yes | Trimmed; not empty after trimming; ≤ 200 characters | FR-002, FR-006, FR-008 |
| `Year` | integer | no | If given: 1948 ≤ year ≤ (current UTC year + 1) | FR-004 |
| `Format` | enum `RecordFormat` | no | One of `LP`, `EP`, `Single` | FR-005 |
| `Country` | text | no | Trimmed; empty after trimming → stored as absent; ≤ 100 characters | FR-005a, FR-006 |
| `CatalogNumber` | text | no | Trimmed; empty → absent; ≤ 50 characters; no format check | FR-006 |
| `Note` | text | no | Trimmed (ends only; inner line breaks kept); empty → absent; ≤ 2,000 characters | FR-006 |
| `AddedAt` | UTC timestamp | yes (generated) | Set from `TimeProvider` on creation | FR-011 |

Notes:

- The Domain checks lengths with .NET `string.Length` (UTF-16 code units). PostgreSQL
  `varchar(n)` counts code points, which is never more than `string.Length`, so the database
  never rejects a value the Domain accepted. Text such as "Björk" and "坂本龍一" counts one per
  character; only rare characters outside the Basic Multilingual Plane (e.g., emoji) count
  as two.
- No uniqueness rule: two records may have identical values (FR-009).
- Creation is the only way to get a valid `Record`: `Record.Create(input, timeProvider)` returns
  either the record or **all** field errors at once (FR-007), so the constructor never holds an
  invalid state.

### Validation error messages (returned per field)

| Field | Condition | Message |
|-------|-----------|---------|
| `artist` | empty | "Artist is required." |
| `artist` | too long | "Artist must be 200 characters or fewer." |
| `title` | empty | "Title is required." |
| `title` | too long | "Title must be 200 characters or fewer." |
| `year` | out of range, or not a JSON integer (e.g. `"late 60s"`, `1959.5`) | "Year must be between 1948 and {currentYear + 1}." |
| `format` | not LP/EP/Single, or not a JSON string | "Format must be LP, EP or Single." |
| `country` | too long | "Country must be 100 characters or fewer." |
| `catalogNumber` | too long | "Catalog number must be 50 characters or fewer." |
| `note` | too long | "Note must be 2,000 characters or fewer." |
| `artist`, `title`, `country`, `catalogNumber`, `note` | not a JSON string (e.g. `"artist": 5`) | "{Artist / Title / Country / Catalog number / Note} must be text." |

A value of the wrong JSON type is reported per field like any other invalid value, together with
every other invalid field in the same request (FR-007); it never hides them.

## Value type: RecordFormat (Domain)

Enum with members `LP`, `EP`, `Single`. Serialized and stored as those exact strings.

## Collection

Not stored as its own entity: with a single collector (FR-015), the collection is the set of
all `Record` rows.

## Persistence (Infrastructure, PostgreSQL)

Table `records` (snake_case names, created by migration `InitialCreate`):

| Column | PostgreSQL type | Null | Notes |
|--------|-----------------|------|-------|
| `id` | `uuid` | not null | Primary key |
| `artist` | `varchar(200)` | not null | |
| `title` | `varchar(200)` | not null | |
| `year` | `integer` | null | |
| `format` | `varchar(10)` | null | Enum stored as string |
| `country` | `varchar(100)` | null | |
| `catalog_number` | `varchar(50)` | null | |
| `note` | `varchar(2000)` | null | |
| `added_at` | `timestamp with time zone` | not null | Index `ix_records_added_at` |

The database enforces lengths and nullability as a second line of defence; the Domain rules are
the source of the user-facing messages.

## Application port

`IRecordStore` (Application) — the only boundary interface for this feature:

- `AddAsync(Record record, CancellationToken)` — persist one record.
- `ListNewestFirstAsync(CancellationToken)` — all records ordered by `AddedAt` descending, then
  `Id` descending.

Implemented by `EfRecordStore` (Infrastructure) using `VinylTrackerDbContext` directly.

## API shapes

See [contracts/records-api.md](contracts/records-api.md). The API exposes `RecordResponse` and
accepts `CreateRecordRequest`; Domain entities are never serialized directly.
