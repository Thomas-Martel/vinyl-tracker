# Contract: Records REST API

**Feature**: [../spec.md](../spec.md) | **Data model**: [../data-model.md](../data-model.md)

Base path: `/api` (served behind the same origin as the web app). JSON bodies use UTF-8 and
camelCase property names. No authentication (FR-015).

Every endpoint below MUST have integration tests covering the success path and each listed
error response (constitution Principle III).

Every error response, whatever its status, has an RFC 9457 problem-details body
(`Content-Type: application/problem+json`). A 500 body never contains exception messages or
stack traces outside the Development environment.

---

## GET /api/records

List the whole collection, newest first (FR-010, FR-011).

### 200 OK

```json
[
  {
    "id": "019a8f3e-6c1d-7b2a-9f00-3c4d5e6f7a8b",
    "artist": "Miles Davis",
    "title": "Kind of Blue",
    "year": 1959,
    "format": "LP",
    "country": "US",
    "catalogNumber": "CL 1355",
    "note": "Original mono pressing",
    "addedAt": "2026-12-03T14:05:12.345Z"
  },
  {
    "id": "019a8f3d-0000-7000-8000-000000000001",
    "artist": "Björk",
    "title": "Debut",
    "year": null,
    "format": null,
    "country": null,
    "catalogNumber": null,
    "note": null,
    "addedAt": "2026-12-03T13:59:00.000Z"
  }
]
```

- Empty collection → `200` with `[]` (FR-012; the UI shows the empty state).
- Absent optional values are `null`, never omitted.
- Order: `addedAt` descending, ties broken by `id` descending.
- No pagination in this feature (spec: "listed in full"; SC-005 targets 5,000 records).

### Errors

| Status | When | Body |
|--------|------|------|
| 500 | Unexpected failure (e.g., database unavailable) | Problem details, no internal details leaked |

---

## POST /api/records

Add one record to the collection (FR-001 – FR-009).

### Request: `CreateRecordRequest`

```json
{
  "artist": "Miles Davis",
  "title": "Kind of Blue",
  "year": 1959,
  "format": "LP",
  "country": "US",
  "catalogNumber": "CL 1355",
  "note": "Original mono pressing"
}
```

| Property | Type | Required | Notes |
|----------|------|----------|-------|
| `artist` | string | yes | Trimmed; 1–200 characters after trimming |
| `title` | string | yes | Trimmed; 1–200 characters after trimming |
| `year` | integer \| null | no | 1948 – (current year + 1) |
| `format` | `"LP"` \| `"EP"` \| `"Single"` \| null | no | Exact, case-sensitive |
| `country` | string \| null | no | ≤ 100 characters; blank → null |
| `catalogNumber` | string \| null | no | ≤ 50 characters; blank → null |
| `note` | string \| null | no | ≤ 2,000 characters; blank → null; line breaks kept |

Missing optional properties are treated as `null`. Unknown properties are ignored. Property
names match case-insensitively (`"Artist"` is `artist`); if a property appears more than once,
the last value wins.

### 201 Created

Body: the created record, same shape as one item of `GET /api/records`, with trimmed values.
No `Location` header (no single-record endpoint exists yet).

### 400 Bad Request — validation failed

RFC 9457 problem details (`Content-Type: application/problem+json`). `errors` contains **every**
invalid field (FR-007), keyed by request property name. Nothing is saved.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "artist": ["Artist is required."],
    "year": ["Year must be between 1948 and 2027."]
  }
}
```

Messages per field are listed in [../data-model.md](../data-model.md#validation-error-messages-returned-per-field).

A property with the wrong JSON type (e.g., `"year": "late 60s"`, `"artist": 5`) is a validation
error for that property, reported in `errors` together with every other invalid field
(messages in data-model.md). Nothing is saved.

### 400 Bad Request — malformed body

Body is not valid JSON, or is valid JSON but not an object (e.g., `[]`): problem details with
status 400 and no `errors`. Nothing is saved.

### Errors

| Status | When |
|--------|------|
| 400 | Validation failed or malformed body (above) |
| 415 | `Content-Type` is not `application/json`; problem details |
| 500 | Unexpected failure (e.g., database unavailable); problem details; no partial record is created |

---

## Required integration test cases

| # | Endpoint | Case | Expect |
|---|----------|------|--------|
| 1 | GET | Empty database | 200, `[]` |
| 2 | GET | Three records added at different times | 200, newest first |
| 3 | GET | Records survive a new `WebApplicationFactory` (app restart) on the same database | Same records and values |
| 4 | POST | All fields valid (spec scenario 1 values) | 201, body echoes values; then GET contains it first |
| 5 | POST | Only artist and title | 201, optional fields `null` |
| 6 | POST | Artist missing / blank `"   "` | 400, `errors.artist`; GET unchanged |
| 7 | POST | Title missing | 400, `errors.title` |
| 8 | POST | Artist and title both missing, year 1820 | 400 with `artist`, `title`, `year` errors together |
| 9 | POST | Year 1947, 1948, next year, next year + 1 (fake clock) | 400, 201, 201, 400 |
| 10 | POST | Format `"LP"`, `"EP"`, `"Single"`, `"CD"`, `"lp"` | 201 ×3, 400 ×2 with `errors.format` |
| 11 | POST | Each text field at its limit and one over | 201 at limit, 400 over with that field's error |
| 12 | POST | Leading/trailing spaces; blank optional fields | Stored trimmed; blank → `null` |
| 13 | POST | Same artist and title twice | 201 twice; two records listed |
| 14 | POST | Non-ASCII artist/title, note with line breaks | Round-trips exactly |
| 15 | POST | `"year": "late 60s"` (with blank artist); other wrong JSON types; invalid JSON; body not an object | 400 problem details; wrong types named in `errors` with every other invalid field; nothing saved |
| 16 | POST | `Content-Type: text/plain` | 415 problem details |
| 17 | POST | Database stopped after the API started; valid body | 500 problem details, no exception details |
| 18 | GET | Database stopped after the API started | 500 problem details, no exception details |

Cases 17–18 use a dedicated PostgreSQL container (not the shared test database) that is stopped
after the API has started, because the API applies migrations at startup and would not start
without a database.
