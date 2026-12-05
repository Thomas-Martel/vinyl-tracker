---

description: "Task list for implementing Add and View Vinyl Records"
---

# Tasks: Add and View Vinyl Records

**Input**: Design documents from `/specs/001-add-vinyl-records/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/records-api.md](contracts/records-api.md),
[quickstart.md](quickstart.md)

**Tests**: Required. The constitution makes test-first non-negotiable (Principle II) and requires
integration tests for every endpoint (Principle III). Every test task MUST be run and seen to
fail for the expected reason before the implementation task that follows it.

**Organization**: Setup puts Docker Compose and lefthook first, then the project skeletons they
run. Tasks are small enough to review one at a time; each touches one concern.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: Which user story this task belongs to (US1, US2)
- Paths are relative to the repository root

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Compose and hooks first, then the empty backend and frontend projects they build,
ending with `docker compose up` serving a placeholder page. These tasks are configuration and
scaffolding only; no feature behavior is written here.

- [X] T001 Create `.gitignore` (`bin/`, `obj/`, `node_modules/`, `dist/`, `.env`, `__pycache__/`, `TestResults/`) and `.gitattributes` (`* text=auto eol=lf`) at the repo root
- [X] T002 Create `.env.example` (`POSTGRES_PASSWORD=`) and `docker-compose.yml` with services `db` (`postgres:18`, volume `pgdata`, `pg_isready` healthcheck, no published port), `api` (build `backend/`, connection string from env, `depends_on: db: condition: service_healthy`, no published port) and `web` (build `frontend/`, publishes `8080:80`, depends on `api`) per research.md R12
- [X] T003 Create root `package.json` (`"private": true`, devDependency `lefthook` 2.2.x exact, script `"prepare": "lefthook install"`) and run `npm install` to install the hooks
- [X] T004 Create `lefthook.yml` per research.md R11 (backend commands use `root: backend/` so `backend/global.json` applies): pre-commit (parallel) `dotnet format VinylTracker.slnx --verify-no-changes` on `*.cs`, `npx biome check` on staged files with root `frontend/`, `npx tsc --noEmit` with glob `frontend/**/*.{ts,tsx}`; pre-push `dotnet build VinylTracker.slnx`, `dotnet test --solution VinylTracker.slnx --no-build`, `npm test` with root `frontend/` (glob `frontend/**`), so commands skip while a side doesn't exist yet
- [X] T005 [P] Create `backend/global.json` (SDK `10.0.100`, `rollForward: latestFeature`, `test.runner: Microsoft.Testing.Platform` — required by the .NET 10 SDK for xUnit v3) and `backend/Directory.Build.props` (`net10.0`, `Nullable` enable, `ImplicitUsings` enable, `TreatWarningsAsErrors` true, `AnalysisLevel` latest-recommended)
- [X] T006 Create `backend/VinylTracker.slnx` with class libraries `backend/src/VinylTracker.Domain`, `backend/src/VinylTracker.Application`, `backend/src/VinylTracker.Infrastructure` and web project `backend/src/VinylTracker.Api`; add project references Application → Domain, Infrastructure → Application, Api → Infrastructure + Application only (Principle I); delete template boilerplate files
- [X] T007 Add packages to `backend/src/VinylTracker.Infrastructure/VinylTracker.Infrastructure.csproj`: `Microsoft.EntityFrameworkCore` 10.0.15, `Microsoft.EntityFrameworkCore.Design` 10.0.15 (PrivateAssets all; moved to the Api project in T024, where `dotnet ef` needs it), `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4; create local tool manifest `backend/.config/dotnet-tools.json` with `dotnet-ef` 10.0.15
- [X] T008 Create test projects `backend/tests/VinylTracker.Domain.Tests` (refs Domain) and `backend/tests/VinylTracker.Api.IntegrationTests` (refs Api) with `xunit.v3` 4.0.3 (no VSTest packages; see T005); integration project also gets `Microsoft.AspNetCore.Mvc.Testing` 10.0.15 and `Testcontainers.PostgreSql` 4.17.0; add both to `backend/VinylTracker.slnx`
- [X] T009 Replace `backend/src/VinylTracker.Api/Program.cs` with a minimal host (no endpoints yet) ending in `public partial class Program;` for `WebApplicationFactory`, and create `backend/Dockerfile` (stage `mcr.microsoft.com/dotnet/sdk:10.0` restore + publish Api, stage `mcr.microsoft.com/dotnet/aspnet:10.0`, listens on 8080) plus `backend/.dockerignore`; set `applicationUrl` to `http://localhost:5000` in `backend/src/VinylTracker.Api/Properties/launchSettings.json` to match the Vite dev proxy (T012)
- [X] T010 Create `frontend/package.json` with exact versions from plan.md's dependency table only (dependencies `solid-js` 2.0.4, `@solidjs/web` 2.0.4, `@ui-sdk/solid` and `@ui-sdk/core` 0.1.0-beta.24; devDependencies `vite` 8.4.x, `@solidjs/vite-plugin` 3.0.1, `typescript` 7, `vitest` 5, `jsdom` 29.1 (31 needs a newer Node 22), `@biomejs/biome` 2.6; the plugin's other peers are optional and NOT installed) and scripts `dev`, `build`, `test` (`vitest run`), `check` (`biome check .`), `typecheck` (`tsc --noEmit`); run `npm install` to create `frontend/package-lock.json`
- [X] T011 [P] Create `frontend/tsconfig.json` (`strict`, `jsx: preserve`, `jsxImportSource: @solidjs/web`, `moduleResolution: bundler`, `noEmit`) and `frontend/biome.json` (formatter + recommended lint rules, ignore `dist/`)
- [X] T012 [P] Create `frontend/vite.config.ts` (Solid plugin, dev proxy `/api` → `http://localhost:5000`, `optimizeDeps.exclude: ["@ui-sdk/core"]`) and `frontend/vitest.config.ts` (`environment: "jsdom"`, Solid plugin, include `src/**/*.test.{ts,tsx}`)
- [X] T013 Create `frontend/index.html`, `frontend/src/main.tsx` (`render(() => <App />, …)` from `@solidjs/web`), placeholder `frontend/src/App.tsx` rendering the heading "Vinyl Tracker", and empty `frontend/src/styles.css`
- [X] T014 Create `frontend/nginx.conf` (serve `/usr/share/nginx/html`, SPA fallback to `index.html`, `location /api/` proxied to `http://api:8080`) and `frontend/Dockerfile` (stage `node:22` `npm ci` + `npm run build`, stage `nginx:alpine`) plus `frontend/.dockerignore`
- [X] T015 Verify setup: `docker compose up --build` starts all three services and `http://localhost:8080` shows "Vinyl Tracker" (quickstart.md §2); a commit touching `frontend/` runs the pre-commit hooks; `dotnet build` (in `backend/`) and `npm --prefix frontend run typecheck` pass

**Checkpoint**: Compose, hooks and empty projects run. No feature code yet.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The `Record` entity, its persistence, the test harness and the shared frontend
types that both stories need. The harness comes before startup and store code so each of those
is driven by a failing test.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [X] T016 Write failing unit tests for the valid path of `Record.Create` in `backend/tests/VinylTracker.Domain.Tests/RecordCreateTests.cs`: all fields given are kept; text is trimmed (note keeps inner line breaks); blank optional text becomes null; `AddedAt` equals the supplied `TimeProvider`'s UTC now; `Id` is a version-7 GUID; also add `backend/tests/VinylTracker.Domain.Tests/FixedTimeProvider.cs` (a `TimeProvider` subclass returning a set instant); once these tests exist, remove `--ignore-exit-code 8` from the pre-push `backend-test` command in `lefthook.yml`
- [X] T017 Implement `backend/src/VinylTracker.Domain/RecordFormat.cs` (enum per data-model.md RecordFormat), `backend/src/VinylTracker.Domain/ValidationResult.cs` (record-or-field-errors result) and `backend/src/VinylTracker.Domain/Record.cs` with `Create(input, TimeProvider)` covering the valid path only, generating data-model.md Record.Id and Record.AddedAt and trimming per data-model.md Record.Artist, Record.Title, Record.Country, Record.CatalogNumber, Record.Note, so T016 passes
- [X] T018 [P] Create the port `backend/src/VinylTracker.Application/IRecordStore.cs` with `AddAsync` and `ListNewestFirstAsync` per data-model.md "Application port"
- [X] T019 Create `backend/src/VinylTracker.Infrastructure/VinylTrackerDbContext.cs` and `backend/src/VinylTracker.Infrastructure/RecordConfiguration.cs` mapping table `records` per data-model.md "Persistence" (column types and lengths for Record.Artist, Record.Title, Record.Year, Record.Format stored as string, Record.Country, Record.CatalogNumber, Record.Note, Record.AddedAt; index `ix_records_added_at`)
- [X] T020 Create `backend/src/VinylTracker.Infrastructure/DependencyInjection.cs` with `AddInfrastructure(connectionString)` registering `VinylTrackerDbContext` with Npgsql (the store is registered later, in T026)
- [X] T021 Create the integration harness: `backend/tests/VinylTracker.Api.IntegrationTests/PostgresFixture.cs` (one `postgres:18` Testcontainer per run as an xUnit v3 assembly fixture, `ResetAsync()` running `TRUNCATE records`), `backend/tests/VinylTracker.Api.IntegrationTests/FixedTimeProvider.cs`, and `backend/tests/VinylTracker.Api.IntegrationTests/ApiFactory.cs` (`WebApplicationFactory<Program>` taking a connection string and overriding `ConnectionStrings:Records` and `TimeProvider`)
- [X] T022 Write a failing harness test in `backend/tests/VinylTracker.Api.IntegrationTests/HarnessTests.cs`: starting `ApiFactory` against the fixture's database leaves a `records` table in place (fails: nothing migrates yet)
- [X] T023 Update `backend/src/VinylTracker.Api/Program.cs`: register `TimeProvider.System`, `AddProblemDetails()`, `AddInfrastructure` with connection string `ConnectionStrings:Records`, and apply migrations at startup with `Database.MigrateAsync()`; set the same key from env in `docker-compose.yml` (T022 now fails at startup: EF Core refuses to migrate while the model has changes not yet in a migration; T024 fixes this)
- [X] T024 Generate the `InitialCreate` migration into `backend/src/VinylTracker.Infrastructure/Migrations/` with `dotnet ef migrations add InitialCreate`; review that the generated SQL matches data-model.md "Persistence", so T022 passes
- [X] T025 Write failing store tests in `backend/tests/VinylTracker.Api.IntegrationTests/RecordStoreTests.cs`, resolving `IRecordStore` from `ApiFactory.Services`: `AddAsync` persists every field; `ListNewestFirstAsync` returns records ordered by `AddedAt` descending, and by `Id` descending when two share the same `AddedAt`
- [X] T026 Implement `backend/src/VinylTracker.Infrastructure/EfRecordStore.cs` (ordering by data-model.md Record.AddedAt descending then Record.Id descending) and register it as `IRecordStore` in `backend/src/VinylTracker.Infrastructure/DependencyInjection.cs`, so T025 passes
- [X] T027 [P] Create shared frontend types in `frontend/src/api/types.ts`: `RecordResponse`, `CreateRecordRequest`, `RecordFormat` (`"LP" | "EP" | "Single"`) and `ProblemDetails`, matching contracts/records-api.md
- [X] T028 [P] Create the test helper `frontend/src/test/render.ts` (renders a component with `@solidjs/web` `render` into a fresh container, returns the container and a dispose function; settles with `flush()`/`await` as documented in research.md R9)

**Checkpoint**: Valid records can be created in the Domain and stored; integration tests run
against a real PostgreSQL; both stories can start.

---

## Phase 3: User Story 1 - Add a record to the collection (Priority: P1) 🎯 MVP

**Goal**: The collector fills in the form and saves a record; invalid input is rejected with a
message per field and nothing is saved.

**Independent Test**: Submit the form with all fields (spec scenario 1) and see the "Saved"
confirmation; submit invalid data and see field errors with the typed values kept. Integration
tests confirm persistence by reading the database directly, so no list endpoint is needed.

### Domain validation (test → implement pairs)

- [X] T029 [US1] Write failing tests in `backend/tests/VinylTracker.Domain.Tests/RecordValidationTests.cs` for required and blank artist and title, with the messages from data-model.md "Validation error messages"
- [X] T030 [US1] Implement required rules for data-model.md Record.Artist and Record.Title in `backend/src/VinylTracker.Domain/Record.cs` so T029 passes
- [X] T031 [US1] Add failing tests to `backend/tests/VinylTracker.Domain.Tests/RecordValidationTests.cs` for each text field at its limit and one over
- [X] T032 [US1] Implement length limits for data-model.md Record.Artist, Record.Title, Record.Country, Record.CatalogNumber, Record.Note in `backend/src/VinylTracker.Domain/Record.cs` so T031 passes
- [X] T033 [US1] Add failing tests to `backend/tests/VinylTracker.Domain.Tests/RecordValidationTests.cs` for year 1947, 1948, current year + 1 and current year + 2 using `FixedTimeProvider`
- [X] T034 [US1] Implement the range rule for data-model.md Record.Year in `backend/src/VinylTracker.Domain/Record.cs` so T033 passes
- [X] T035 [US1] Add failing tests to `backend/tests/VinylTracker.Domain.Tests/RecordValidationTests.cs` for format `LP`, `EP`, `Single` accepted and `CD`, `lp` rejected, and for several invalid fields reported together in one result
- [X] T036 [US1] Implement parsing of data-model.md Record.Format (exact, case-sensitive) and collect all field errors in one result in `backend/src/VinylTracker.Domain/Record.cs` so T035 passes

### POST /api/records (test → implement)

- [X] T037 [US1] Write failing integration tests in `backend/tests/VinylTracker.Api.IntegrationTests/PostRecordTests.cs` for contract cases 4 (all fields → 201, row saved), 5 (only artist and title), 12 (trimming, blank → null), 13 (duplicates) and 14 (non-ASCII, line breaks), asserting the stored row via `VinylTrackerDbContext`
- [X] T038 [US1] Add failing integration tests to `backend/tests/VinylTracker.Api.IntegrationTests/PostRecordTests.cs` for contract cases 6, 7, 8, 9, 10 and 11 (400 problem details with the expected `errors` keys; no row saved)
- [X] T039 [US1] Add failing integration tests to `backend/tests/VinylTracker.Api.IntegrationTests/PostRecordTests.cs` for contract cases 15 (`"year": "late 60s"`, invalid JSON → 400 `application/problem+json`, `errors.year` when known), 16 (`text/plain` → 415 `application/problem+json`) and 17 (database unavailable: start `ApiFactory` on a dedicated PostgreSQL container, stop that container, POST a valid record → 500 `application/problem+json` without exception details)
- [X] T040 [P] [US1] Create `CreateRecordRequest` and `RecordResponse` in `backend/src/VinylTracker.Api/RecordDtos.cs` per contracts/records-api.md (camelCase, nulls written, `format` as string)
- [X] T041 [P] [US1] Implement the use case `backend/src/VinylTracker.Application/AddRecord.cs` (calls `Record.Create`, on success `IRecordStore.AddAsync`, returns the record or the field errors)
- [X] T042 [US1] Implement `POST /api/records` in `backend/src/VinylTracker.Api/RecordEndpoints.cs` (201 with `RecordResponse`, no `Location`; `Results.ValidationProblem` on errors), register `AddRecord` and map the endpoints in `backend/src/VinylTracker.Api/Program.cs`, so T037 and T038 pass
- [X] T043 [US1] Make JSON binding failures return 400 `application/problem+json` naming the property when known, in `backend/src/VinylTracker.Api/Program.cs`, so the case-15 tests in T039 pass
- [X] T044 [US1] Add `UseExceptionHandler()` and `UseStatusCodePages()` in `backend/src/VinylTracker.Api/Program.cs` so 415 and unhandled failures return problem details (no exception details outside Development), so the case-16 and case-17 tests in T039 pass

### Frontend: API client

- [X] T045 [US1] Write failing tests in `frontend/src/api/records.test.ts` for `createRecord`: 201 → `{ ok: true, record }`; 400 problem details → `{ ok: false, errors }` keyed by field; network failure or 5xx → `{ ok: false, error }` with a user-facing message (stub `fetch` with `vi.stubGlobal`)
- [X] T046 [US1] Implement `createRecord` in `frontend/src/api/records.ts` so T045 passes

### Frontend: add form

- [X] T047 [US1] Write failing tests in `frontend/src/records/AddRecordForm.test.tsx`: every field has a label; artist and title are `required`; `maxlength` matches data-model.md; format offers none, LP, EP, Single; submitting sends the typed values to the `onAdd` prop
- [X] T048 [US1] Implement `frontend/src/records/AddRecordForm.tsx` with `@ui-sdk/solid` `Field`, `FieldLabel`, `FieldError`, `Input`, `Textarea`, `Select` (items `LP`, `EP`, `Single` plus none) and `Button`; uncontrolled inputs; year as a text `Input` with `inputmode="numeric"`; `onAdd` prop returning `Promise<result>`; so T047 passes
- [X] T049 [US1] Add failing tests to `frontend/src/records/AddRecordForm.test.tsx`: server field errors appear under the matching fields via `<Field invalid>` and the typed values stay; editing a field clears its server error; a non-integer year ("late 60s") shows the year message without calling `onAdd`; a general failure shows a form-level error and keeps values
- [X] T050 [US1] Implement error display and the client-side whole-number check for data-model.md Record.Year in `frontend/src/records/AddRecordForm.tsx` so T049 passes
- [X] T051 [US1] Add failing tests to `frontend/src/records/AddRecordForm.test.tsx`: while saving the button reads "Saving…" and is disabled; on success the form resets and shows "Saved {title}"
- [X] T052 [US1] Implement the saving state with a `createOptimistic(false)` flag and the reset-on-success behavior in `frontend/src/records/AddRecordForm.tsx` so T051 passes

### Frontend: wiring

- [X] T053 [US1] Write failing tests in `frontend/src/App.test.tsx` with `fetch` stubbed (`GET /api/records` → `[]`, `POST /api/records` per test): `App` renders the add form; submitting it sends `POST /api/records` with the typed values as JSON and shows "Saved {title}"; a 400 response shows the field error from the server
- [X] T054 [US1] Create `frontend/src/records/collection.ts` exporting `createCollection()` that returns `addRecord = action(function* (input) { … yield createRecord(input) … })` (Solid 2.0 `action`, per research.md R7), and render `<AddRecordForm onAdd={collection.addRecord} />` from `frontend/src/App.tsx` with the collection created inside `App`, so T053 passes
- [X] T055 [P] [US1] Style the form in `frontend/src/styles.css` (labels above inputs, error text color, works at phone width)
- [X] T056 [US1] Validate US1 with quickstart.md manual checks 2–7 (excluding list-only parts) against `docker compose up --build`

**Checkpoint**: Records can be added through the UI with full validation; they persist in
PostgreSQL.

---

## Phase 4: User Story 2 - View the collection (Priority: P2)

**Goal**: The collector sees every record with all fields, newest first, an empty state when
there are none, and the list survives restarts.

**Independent Test**: Seed records directly in the database, open the app in a new session and
see them all, newest first; with an empty database see the empty-state message.

### GET /api/records (test → implement)

- [X] T057 [US2] Write failing integration tests in `backend/tests/VinylTracker.Api.IntegrationTests/GetRecordsTests.cs` for contract cases 1 (empty → `[]`), 2 (three records seeded through `IRecordStore` with different `AddedAt` → newest first, all fields, nulls present), 3 (records still listed by a second `ApiFactory` instance on the same database) and 18 (database unavailable, set up as in T039 → 500 `application/problem+json`)
- [X] T058 [P] [US2] Implement the use case `backend/src/VinylTracker.Application/ListRecords.cs` (returns `IRecordStore.ListNewestFirstAsync`)
- [X] T059 [US2] Implement `GET /api/records` in `backend/src/VinylTracker.Api/RecordEndpoints.cs` returning `RecordResponse[]`, register `ListRecords` in `backend/src/VinylTracker.Api/Program.cs`, and, if US1's T044 is not yet done, add `UseExceptionHandler()` and `UseStatusCodePages()` as described there, so T057 passes

### Frontend: list

- [X] T060 [US2] Add failing tests to `frontend/src/api/records.test.ts` for `listRecords`: 200 → array of `RecordResponse`; non-2xx or network failure → thrown `Error` with a user-facing message
- [X] T061 [US2] Implement `listRecords` in `frontend/src/api/records.ts` so T060 passes
- [X] T062 [US2] Write failing tests in `frontend/src/records/RecordList.test.tsx`: renders a row per record with artist, title, year, format, country, catalog number and note in the given order; empty array shows "Your collection is empty" with a prompt to add the first record; a note's line break is preserved
- [X] T063 [US2] Implement `frontend/src/records/RecordList.tsx` (`records` prop; `<For each={props.records} keyed={r => r.id} fallback={…}>`; table markup; note cell with `white-space: pre-line`) so T062 passes
- [X] T064 [US2] Add failing tests to `frontend/src/App.test.tsx` with `fetch` stubbed: on open, `App` requests `GET /api/records` and lists the returned records; an empty response shows the empty state; a failed load shows the error message
- [X] T065 [US2] Add `records = createMemo(() => listRecords())` to `createCollection()` in `frontend/src/records/collection.ts` (create the file with this alone if US1 is not done), and render `<Errored>` → `<Loading fallback="Loading collection…">` → `<RecordList records={collection.records()} />` in `frontend/src/App.tsx` (Solid 2.0 APIs only, per research.md R7), so T064 passes
- [X] T066 [US2] Add a failing test to `frontend/src/App.test.tsx`: after a successful add through the form, the new record appears first in the list without reloading (FR-014)
- [X] T067 [US2] Call `refresh(records)` after a successful `createRecord` inside `addRecord` in `frontend/src/records/collection.ts` so T066 passes
- [X] T068 [P] [US2] Style the list in `frontend/src/styles.css` (readable table; horizontal scroll at phone width)
- [X] T069 [US2] Validate US2 with quickstart.md manual checks 1, 2 (list part) and 8 against `docker compose up --build`, and confirm SC-004: in the browser's network panel, the save request plus the list refresh finish within 1 s of pressing Save; record the measurement in `specs/001-add-vinyl-records/quickstart.md`

**Checkpoint**: Both stories work; the full spec is delivered.

---

## Phase 5: Polish & Cross-Cutting Concerns

**Purpose**: Spec-wide checks and documentation

- [X] T070 Verify SC-005: seed 5,000 records (e.g., a loop of `curl` POSTs as in quickstart.md §5) and confirm the list renders in under 2 seconds; record the result in `specs/001-add-vinyl-records/quickstart.md`
- [X] T071 Verify the failure edge case and LAN access: quickstart.md manual checks 9 and 10 (FR-016), including that only port 8080 is published (`docker compose ps`)
- [X] T072 [P] Write `README.md` at the repo root: what the app is, prerequisites, `cp .env.example .env`, `npm install`, `docker compose up --build`, how to run tests, link to `specs/001-add-vinyl-records/quickstart.md`
- [X] T073 Review against the constitution: no 1.x Solid APIs (`grep` for `createResource`, `Suspense`, `onMount`, `solid-js/web`, `solid-js/store`), no package outside plan.md's dependency table, project references point inward only, no interface besides `IRecordStore`
- [X] T074 Run all gates from a clean clone: `npm install`, `dotnet build` and `dotnet test` (both in `backend/`), `npm --prefix frontend run check`, `npm --prefix frontend run typecheck`, `npm --prefix frontend test`, and a `git push` that runs the pre-push hook

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies. T002–T004 (Compose, lefthook) come first by request;
  Compose only builds successfully once T009 and T014 exist, which T015 verifies.
- **Foundational (Phase 2)**: Depends on Setup. Blocks both stories.
- **US1 (Phase 3)**: Depends on Foundational only.
- **US2 (Phase 4)**: Depends on Foundational. Only T066–T067 (show a newly added record, FR-014)
  depend on US1 (T054); the rest of US2 can be built before or alongside US1.
- **Polish (Phase 5)**: Depends on both stories.

### Within Each Phase

- A test task always precedes its implementation task and must fail first (Principle II).
  If a later test passes immediately because an earlier story already built the behavior (e.g.,
  T057's case 18 after T044), that is expected; it is not new behavior.
- Foundational: harness (T021) and failing harness test (T022) before startup code (T023) and
  the migration (T024); failing store tests (T025) before the store (T026).
- Domain → Application → Api on the backend; API client → component → App wiring on the
  frontend.
- Tasks editing the same file run in order (e.g., T030 → T032 → T034 → T036 on `Record.cs`;
  T042 → T043 → T044 on `Program.cs`; T053 → T064 → T066 on `App.test.tsx`).

### Parallel Opportunities

- Setup: T005 with T010; T011 with T012.
- Foundational: T018, T027 and T028 alongside the Domain/Infrastructure chain.
- US1: backend (T029–T044) and frontend (T045–T052) run in parallel once the contract is fixed;
  T040 and T041 together.
- US2: backend (T057–T059) and frontend (T060–T063) in parallel; whole of US2 except T066–T067 in
  parallel with US1 (coordinate edits to `App.tsx`, `App.test.tsx` and `collection.ts`).

---

## Parallel Example: User Story 1

```text
# Backend and frontend tracks after Phase 2:
Track A: T029 → T030 → T031 → T032 → T033 → T034 → T035 → T036 → T037 → T038 → T039 → (T040 ∥ T041) → T042 → T043 → T044
Track B: T045 → T046 → T047 → T048 → T049 → T050 → T051 → T052
Join:    T053 → T054 → T055 → T056
```

## Parallel Example: User Story 2

```text
Track A: T057 → T058 → T059
Track B: T060 → T061 → T062 → T063 → T064 → T065
Join:    T066 → T067 (needs US1's T054) → T068 → T069
```

---

## Implementation Strategy

### MVP First

1. Phase 1 Setup (Compose and hooks working with empty projects).
2. Phase 2 Foundational.
3. Phase 3 US1: records can be added with full validation — demonstrable through the form's
   confirmation and the database.
4. **Stop and validate** (T056). A collector-facing MVP is US1 + US2, since viewing is how the
   collection becomes useful; US2 is small once US1 is in.

### Incremental Delivery

1. Setup + Foundational → stack runs end to end.
2. US1 → add records → validate → commit.
3. US2 → view records → validate → commit.
4. Polish → performance, LAN check, README, constitution review.

---

## Notes

- Commit after each task or test/implementation pair; hooks run on every commit and push.
- [P] tasks touch different files and have no dependency on unfinished tasks.
- Field constraints come from [data-model.md](data-model.md); tasks cite them instead of
  restating them.
- Never bypass hooks with `--no-verify`.

## Phase 6: Convergence

- [X] T075 CRITICAL: Make the pre-push hook run the build and all backend and frontend tests on every push, including the first push of a new branch (today `glob: "*"` in `lefthook.yml` makes lefthook skip all three commands with "no matching push files" when the branch has no upstream); verify with a first push of a new branch to a throwaway bare remote per Constitution (Development Workflow: git hooks) (contradicts)
- [X] T076 CRITICAL: Add the missing failing-first integration tests to `backend/tests/VinylTracker.Api.IntegrationTests/PostRecordTests.cs` for `BadRequestExceptionHandler` behavior that has no test: a wrong-typed non-year property (e.g. `"artist": 5`) returns 400 problem details with `errors.artist`, and decide its message (it is not in data-model.md's message list; add it there via `/speckit-plan` or reuse a listed one) per Constitution II (partial)
- [X] T077 CRITICAL: Add tests to `frontend/src/records/AddRecordForm.test.tsx` and `frontend/src/App.test.tsx` for behavior written without a test — the guard that ignores a second submit while saving, the "Saved {title}" message clearing when the collector edits a field, and the "Loading collection…" fallback shown while `GET /api/records` is pending — or remove any of that behavior the tests show is not wanted per Constitution II (partial)
- [X] T078 CRITICAL: Add tests to `frontend/src/api/records.test.ts` for the unreadable-body branches of `createRecord` (201 with a non-JSON body → `{ ok: false, error }`) and `listRecords` (200 with a non-JSON body → thrown user-facing `Error`) per Constitution II (partial)
- [X] T079 Write failing tests, then make `POST /api/records` report every invalid field when `year` is not a whole number (e.g. `{"artist":"   ","title":"T","year":"late 60s"}` must return both `errors.artist` and `errors.year`; today the binding failure stops at `year`) per FR-007 and contracts/records-api.md case 15 (partial)
- [X] T080 Write failing tests, then make `AddRecordForm` show every invalid field when the year is not a whole number (e.g. artist of only spaces plus year "late 60s" must show the artist error too; today the client year check returns only the year error and never asks the server) per FR-007 and US1/AC3 (partial)
- [X] T081 Complete quickstart.md manual check 10 from a second physical device on the home network (phone or laptop), and record the result under "Result: checks 9 and 10" in `specs/001-add-vinyl-records/quickstart.md` per FR-016 and T071 (partial)
- [X] T082 Reconcile the frontend design notes with the code: plan.md ("Frontend data flow") and research.md R7 say `RecordList` wraps `<For keyed>` in `<Errored>`/`<Loading>` with a `For` fallback for the empty state, while the code puts `<Errored>`/`<Loading>` in `App.tsx` (as T065 asks) and uses `<Show>` for the empty state; update the notes via `/speckit-plan` or change the code to match per plan: frontend data flow (contradicts)
- [X] T083 Add an integration test to `backend/tests/VinylTracker.Api.IntegrationTests/PostRecordTests.cs` that a `POST /api/records` body with unknown properties is accepted and they are ignored, as the contract states per contracts/records-api.md (Request: "Unknown properties are ignored") (partial)

## Phase 7: Convergence

- [X] T084 CRITICAL: Pin with integration tests in `backend/tests/VinylTracker.Api.IntegrationTests/PostRecordTests.cs` how `CreateRecordRequest.Read` matches property names — today `StringComparer.OrdinalIgnoreCase` in `backend/src/VinylTracker.Api/RecordDtos.cs` accepts `"Artist"` and a repeated property keeps the last value, and no test covers either; keep the behavior with tests, or make matching exact camelCase as contracts/records-api.md states, test-first per Constitution II (partial)
- [X] T085 CRITICAL: Add a test to `frontend/src/records/AddRecordForm.test.tsx` that a server error on `format` clears when another format is chosen (`onValueChange={() => clearError("format")}` in `AddRecordForm.tsx` has no test; only text inputs are covered) per Constitution II (partial)
- [X] T086 CRITICAL: Add a test to `frontend/src/App.test.tsx` that a failed add (400 or 500) does not reload the collection (`if (result.ok)` around `refresh(records)` in `frontend/src/records/collection.ts` is untested; the FR-014 test covers only the success path) per Constitution II (partial)
- [X] T087 CRITICAL: Cover or remove the non-`Error` branch of the `<Errored>` fallback in `frontend/src/App.tsx` (`error() instanceof Error ? … : loadFailed`): `listRecords` only ever throws an `Error`, so either test a non-`Error` failure or drop the branch per Constitution II (partial)
