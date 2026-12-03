# Feature Specification: Add and View Vinyl Records

**Feature Branch**: `001-add-vinyl-records`

**Created**: 2026-12-03

**Status**: Draft

**Input**: User description: "As a collector, I can add a vinyl record to my collection by entering its artist, title, release year, format (LP, EP, single), country, catalog number and an optional note, and I can view my collection as a list showing those fields. The collection persists between sessions. Artist and title are required; year must be a plausible year if given. Single user, no authentication."

## Clarifications

### Session 2026-12-03

- Q: Should format (LP, EP or Single) be required when adding a record, or optional? → A: Optional; a record can be saved without a format.
- Q: What range of release years should the app accept as plausible? → A: 1948 through the year after the current year.
- Q: Should country be typed as free text, or picked from a fixed list of countries? → A: Free text, up to 100 characters.
- Q: In what order should records appear in the collection list? → A: Most recently added first.
- Q: Since there's no sign-in, who should be able to reach the app over the network? → A: Any device on the collector's home network.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Add a record to the collection (Priority: P1)

The collector fills in a form with a record's artist, title and, optionally, its release year,
format, country, catalog number and a note, then saves it. The record appears in their
collection. If required information is missing or the year is not plausible, the collector is
told what to fix and nothing is saved.

**Why this priority**: Without adding records there is no collection; this is the core value of
the product.

**Independent Test**: Add a record with all fields filled, then confirm it appears in the
collection with exactly the entered values. Try invalid inputs and confirm they are rejected
with a clear message.

**Acceptance Scenarios**:

1. **Given** an empty collection, **When** the collector enters artist "Miles Davis", title
   "Kind of Blue", year 1959, format LP, country "US", catalog number "CL 1355", note
   "Original mono pressing" and saves, **Then** the collection contains one record showing
   exactly those values.
2. **Given** the add form, **When** the collector enters only artist and title and saves,
   **Then** the record is saved and the optional fields are shown as empty.
3. **Given** the add form, **When** the collector leaves artist or title empty (or only spaces)
   and saves, **Then** the record is not saved and the collector sees which field is required.
4. **Given** the add form, **When** the collector enters year 1820 or a year two or more years
   in the future and saves, **Then** the record is not saved and the collector sees the accepted
   year range.
5. **Given** a record already in the collection, **When** the collector adds a record with the
   same artist and title, **Then** both records are kept (collectors may own multiple copies).
6. **Given** the collector has entered values and the save is rejected, **When** the error is
   shown, **Then** the values already entered remain in the form so they can be corrected.

---

### User Story 2 - View the collection (Priority: P2)

The collector opens the application and sees every record in their collection as a list, each
row showing artist, title, release year, format, country, catalog number and note. The
collection is still there after closing and reopening the application.

**Why this priority**: Viewing is how the collector gets value from what they entered; it
depends on records existing, so it follows adding.

**Independent Test**: With records already present, open the application in a new session and
confirm all records are listed with all fields, in the stated order.

**Acceptance Scenarios**:

1. **Given** the collection has records, **When** the collector opens the collection, **Then**
   every record is listed with artist, title, year, format, country, catalog number and note.
2. **Given** the collector added records and closed the application, **When** they open it
   again later (including after the application has been restarted), **Then** the same records
   are listed with unchanged values.
3. **Given** the collection is empty, **When** the collector opens it, **Then** they see a
   message that the collection is empty and a way to add the first record.
4. **Given** records added one after another, **When** the collection is listed, **Then** the
   most recently added record is first and the earliest added is last.

---

### Edge Cases

- Leading and trailing spaces in any text field are removed before saving; a required field
  containing only spaces counts as empty.
- Text cannot be entered beyond the field's limit (see FR-006). If longer text still reaches
  the system (for example, through the API), it is rejected with a message naming the field and
  the limit.
- Non-numeric year input (e.g., "late 60s") is rejected with the accepted year range shown.
- Notes may contain line breaks and are displayed with them preserved.
- Artist and title with non-ASCII characters (e.g., "Björk", "坂本龍一") are saved and shown
  exactly as entered.
- If saving fails because the system is unavailable, the collector sees an error, the form
  keeps their values, and no partial record is created.
- Large collections (thousands of records) are listed in full.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The collector MUST be able to add a record by entering artist, title, release
  year, format, country, catalog number and note.
- **FR-002**: Artist and title MUST be required; a record without either MUST NOT be saved.
- **FR-003**: Release year, format, country, catalog number and note MUST be optional.
- **FR-004**: When given, release year MUST be a whole number from 1948 through the year after
  the current year (1948 is when the LP format was introduced; the extra year allows announced
  releases); any other value MUST be rejected.
- **FR-005**: Format, when given, MUST be one of LP, EP or Single, chosen from a fixed list.
- **FR-005a**: Country MUST be free text (e.g., "US", "Japan", "Europe"), not chosen from a
  list.
- **FR-006**: Text fields MUST have maximum lengths: artist 200, title 200, country 100,
  catalog number 50, note 2,000 characters.
- **FR-007**: When a save is rejected, the system MUST tell the collector every invalid field
  and why, and MUST keep the entered values in the form.
- **FR-008**: The system MUST trim leading and trailing spaces from text fields before
  validating and saving.
- **FR-009**: Duplicate records (same artist and title, or any other identical values) MUST be
  allowed.
- **FR-010**: The collector MUST be able to view all records in the collection as a list showing
  artist, title, release year, format, country, catalog number and note.
- **FR-011**: The list MUST be ordered by when each record was added, most recent first.
- **FR-012**: The list MUST show an empty-state message when the collection has no records.
- **FR-013**: Saved records MUST persist across sessions and application restarts.
- **FR-014**: A newly added record MUST appear at the top of the collection list immediately
  after a successful save, without the collector reloading anything.
- **FR-015**: The application MUST serve a single collector and MUST NOT require sign-in.
- **FR-016**: The application MUST be reachable from any device on the collector's home network
  (e.g., a phone or laptop) and MUST NOT be exposed to the internet by default.

### Key Entities

- **Record**: one physical vinyl record owned by the collector. Attributes: artist (required),
  title (required), release year, format (LP, EP or Single), country, catalog number, note, and
  the moment it was added. Each record is distinct even when its values match another record.
- **Collection**: all records belonging to the single collector.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A collector can add a record with all fields filled in under 1 minute.
- **SC-002**: 100% of saved records are still listed with identical values after the
  application is restarted.
- **SC-003**: 100% of attempts to save a record without artist or title, or with an implausible
  year, are rejected with a message naming the field.
- **SC-004**: A newly saved record is visible in the list within 1 second of saving.
- **SC-005**: A collection of 5,000 records is listed in full within 2 seconds of opening it.
- **SC-006**: A first-time collector adds their first record successfully on the first attempt
  without instructions.

## Assumptions

- Catalog number is free text with no format validation; labels use many formats.
- Editing and deleting records, searching, filtering, sorting options, cover images and lookup
  of release details from external catalogs are out of scope for this feature.
- The collector uses the application from one place at a time; concurrent editing is not a
  concern.
- The collector's home network is trusted: anyone on it may use the application. It is not
  exposed to the internet.
