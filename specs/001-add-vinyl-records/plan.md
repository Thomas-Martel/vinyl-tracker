# Implementation Plan: Add and View Vinyl Records

**Branch**: `001-add-vinyl-records` | **Date**: 2026-12-03 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-add-vinyl-records/spec.md`

## Summary

A collector adds vinyl records (artist and title required; year, format, country, catalog number
and note optional) and sees the whole collection newest first, stored in PostgreSQL so it
survives restarts. This first feature also lays down the whole stack from the constitution: a
.NET 10 Clean Architecture backend (Domain / Application / Infrastructure / Api) exposing
`GET` and `POST /api/records`, EF Core with a first migration, a Solid 2.0 + TypeScript (strict)
frontend built with `@ui-sdk/solid`, Docker Compose to start everything, and lefthook git
hooks. Validation rules live in the Domain and come back as problem details; every endpoint is
covered by integration tests against a real PostgreSQL started by Testcontainers. Details and
alternatives are in [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (LTS, SDK 10.0.x); TypeScript 7 (strict) on Node.js 22

**Primary Dependencies**:

| Package | Version | Where | Justification (Principle IV) |
|---------|---------|-------|------------------------------|
| Microsoft.EntityFrameworkCore | 10.0.15 | Infrastructure | Mandated by the constitution |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | Api (design-time only, `PrivateAssets all`) | Required by `dotnet ef` in the startup project to generate migrations; not shipped |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | Infrastructure | PostgreSQL provider for EF Core |
| xunit.v3 | 4.0.3 | tests | Test framework; runs on Microsoft.Testing.Platform (opted in via `backend/global.json`), so the VSTest packages `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio` are not needed |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.15 | integration tests | `WebApplicationFactory`, required by Principle III |
| Testcontainers.PostgreSql | 4.17.0 | integration tests | Throwaway real PostgreSQL per run; see [research.md R6](research.md#r6-integration-tests-against-real-postgresql-principle-iii-iv-justification) |
| solid-js, @solidjs/web | 2.0.4 | frontend | Mandated by the constitution |
| @ui-sdk/solid, @ui-sdk/core | 0.1.0-beta.24 (exact) | frontend | Mandated by the constitution |
| vite, @solidjs/vite-plugin | 8.4.x / 3.0.1 | frontend (dev) | Build and dev server for Solid 2. The plugin's other peers (`@babel/core`, `@solidjs/babel-plugin`, `@solidjs/start-devtools`, `@testing-library/jest-dom`) are optional and not installed; it compiles with its own `@solidjs/compiler` dependency |
| typescript | 7.x | frontend (dev) | Type checking |
| vitest, jsdom | 5.1.x / 29.1.x | frontend (dev) | Component tests. jsdom 30+ needs Node ≥ 22.22.2; 29.x supports Node 22.13+ |
| @biomejs/biome | 2.6.x | frontend (dev) | Format + lint in one package (replaces ESLint + Prettier) |
| lefthook | 2.2.x | repo root (dev) | Git hooks, mandated by the constitution |

Deliberately not added: MediatR, AutoMapper, FluentValidation, FluentAssertions, Respawn,
`Microsoft.Extensions.TimeProvider.Testing`, Swashbuckle/OpenAPI generators,
`@solidjs/testing-library`, MSW, ESLint, Prettier, Tailwind (reasons in research.md).

**Storage**: PostgreSQL 18 (`postgres:18` image) with a named Docker volume; schema managed by
EF Core migrations, applied at API startup.

**Testing**: Backend: xUnit v3 Domain unit tests; API integration tests with
`WebApplicationFactory<Program>` + Testcontainers PostgreSQL. Frontend: Vitest + jsdom
component tests with stubbed `fetch`. All written test-first.

**Target Platform**: Linux containers via Docker Compose on the collector's computer; used from
modern browsers on the home network (desktop and mobile).

**Project Type**: Web application (REST API backend + single-page frontend) in one repository.

**Performance Goals**: New record visible ≤ 1 s after save (SC-004); 5,000-record list shown
≤ 2 s (SC-005).

**Constraints**: One published port (8080) reachable on the LAN, database and API not
published (FR-016); no sign-in (FR-015); Solid 2.0 APIs only (no `createResource`, `Suspense`,
`onMount` or other 1.x patterns); `@ui-sdk/core` excluded from Vite dependency pre-bundling.

**Scale/Scope**: One collector, up to ~5,000 records; 2 endpoints, 1 table, 1 screen (form +
list).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / rule | How this plan complies | Pre | Post |
|------------------|------------------------|-----|------|
| I. Clean Architecture | Four projects; references only point inward (Api → Infrastructure → Application → Domain). Validation in Domain. Endpoints return `RecordResponse` DTOs, never `Record`. | ✅ | ✅ |
| II. Test-First | tasks will order each test before its implementation: Domain rules, each endpoint case in [contracts](contracts/records-api.md#required-integration-test-cases), each component behavior. | ✅ | ✅ |
| III. Endpoint integration tests | Both endpoints: success + every documented error, including 500 (18 cases listed in the contract), over HTTP via `WebApplicationFactory`, real PostgreSQL via Testcontainers; no InMemory/SQLite. Discogs not involved. | ✅ | ✅ |
| IV. Minimal Dependencies | Every package listed above with a reason; Testcontainers justified in research R6; rejected packages listed. | ✅ | ✅ |
| V. No Premature Abstractions | One interface (`IRecordStore`), an Application port at the persistence boundary (explicitly allowed). `DbContext` used directly; no generic repository, mediator or mapper; BCL `TimeProvider` instead of a custom clock. | ✅ | ✅ |
| Stack: one repo, ASP.NET Core + EF Core, PostgreSQL via migrations, Solid 2.0 + strict TS + ui-sdk, REST, problem-details errors | As specified in Technical Context and the contract. | ✅ | ✅ |
| Stack: Discogs only from Infrastructure | Not used in this feature. | ✅ | ✅ |
| Stack: `docker compose up` starts backend, frontend, PostgreSQL; secrets via environment | Three services; `POSTGRES_PASSWORD` from gitignored `.env`. | ✅ | ✅ |
| Workflow: lefthook runs format, lint, type check, fast tests | pre-commit: `dotnet format`, Biome, `tsc`; pre-push: build + all tests. | ✅ | ✅ |

**Result**: passes before research and after design. No violations, so Complexity Tracking is
empty.

## Project Structure

### Documentation (this feature)

```text
specs/001-add-vinyl-records/
├── plan.md              # This file
├── research.md          # Phase 0: decisions and justifications
├── data-model.md        # Phase 1: Record entity, rules, table
├── quickstart.md        # Phase 1: how to run and validate
├── contracts/
│   └── records-api.md   # Phase 1: REST contract + required integration test cases
├── checklists/
│   └── requirements.md  # Spec quality checklist
└── tasks.md             # Phase 2 output (/speckit-tasks — not created here)
```

### Source Code (repository root)

```text
backend/
├── VinylTracker.slnx
├── global.json                      # pins SDK 10.0.x
├── Directory.Build.props            # net10.0, nullable, TreatWarningsAsErrors, analyzers
├── Dockerfile                       # sdk:10.0 build → aspnet:10.0 runtime
├── src/
│   ├── VinylTracker.Domain/         # no package references
│   │   ├── Record.cs                # Create(...) → Record or field errors
│   │   ├── RecordFormat.cs
│   │   ├── RecordInput.cs           # raw values entered, before validation
│   │   └── ValidationResult.cs      # record-or-errors result
│   ├── VinylTracker.Application/    # references Domain only
│   │   ├── IRecordStore.cs          # port: AddAsync, ListNewestFirstAsync
│   │   ├── AddRecord.cs             # use case
│   │   └── ListRecords.cs           # use case
│   ├── VinylTracker.Infrastructure/ # EF Core + Npgsql
│   │   ├── VinylTrackerDbContext.cs
│   │   ├── RecordConfiguration.cs   # table/column mapping, lengths, index
│   │   ├── EfRecordStore.cs
│   │   ├── DependencyInjection.cs   # AddInfrastructure(connectionString)
│   │   └── Migrations/              # InitialCreate
│   └── VinylTracker.Api/            # composition root
│       ├── Program.cs               # DI, ProblemDetails, migrate on startup, map endpoints
│       ├── RecordEndpoints.cs       # GET/POST /api/records
│       ├── RecordDtos.cs            # CreateRecordRequest, RecordResponse
│       └── BadRequestExceptionHandler.cs # binding failures (bad JSON, 415) → problem details
└── tests/
    ├── VinylTracker.Domain.Tests/           # unit tests for Record.Create rules
    └── VinylTracker.Api.IntegrationTests/   # WebApplicationFactory + Testcontainers
        ├── PostgresFixture.cs               # one container per run, TRUNCATE per test
        ├── FixedTimeProvider.cs             # hand-written fake clock
        ├── ApiFactory.cs                    # WebApplicationFactory<Program> with test DB + clock
        ├── ApiTest.cs                       # base for endpoint tests: fresh API, emptied DB, fixed clock
        ├── HarnessTests.cs                  # startup migration creates the schema
        ├── RecordStoreTests.cs              # EfRecordStore add + newest-first ordering
        ├── GetRecordsTests.cs
        ├── PostRecordTests.cs
        └── UnavailableDatabaseTests.cs      # cases 17–18: dedicated container stopped after startup

frontend/
├── package.json                     # exact versions; scripts: dev, build, test, check, typecheck
├── tsconfig.json                    # strict, jsxImportSource @solidjs/web
├── vite.config.ts                   # solid plugin, /api proxy for dev, optimizeDeps.exclude @ui-sdk/core
├── vitest.config.ts                 # jsdom
├── biome.json
├── index.html
├── Dockerfile                       # node:22 build → nginx:alpine
├── nginx.conf                       # static files + /api/ proxy to api:8080
└── src/
    ├── main.tsx                     # render(() => <App />, root)
    ├── App.tsx                      # page layout: form above list
    ├── App.test.tsx                 # wiring: add via action, list load/error, refresh after add
    ├── styles.css
    ├── api/
    │   ├── records.ts               # listRecords, createRecord (typed fetch, problem-details parsing)
    │   └── records.test.ts
    ├── records/
    │   ├── collection.ts            # records = createMemo(listRecords); addRecord = action(...)
    │   ├── AddRecordForm.tsx        # ui-sdk Field/Input/Textarea/Select/Button
    │   ├── AddRecordForm.test.tsx
    │   ├── RecordList.tsx           # table via <For keyed>; <Show> empty state
    │   └── RecordList.test.tsx
    └── test/
        ├── setup.ts                 # jsdom stub for getAnimations (used by ui-sdk popups)
        ├── form.ts                  # fill/submit/chooseFormat helpers shared by form and App tests
        ├── render.ts                # tiny render-into-container helper + settle()
        └── render.test.tsx          # smoke test proving the harness (Solid 2.0 in jsdom)

docker-compose.yml                   # db, api, web; only web publishes 8080
.env.example                         # POSTGRES_PASSWORD=
lefthook.yml                         # pre-commit + pre-push commands
package.json                         # private; devDependency lefthook; "prepare": "lefthook install"
.gitignore                           # bin/, obj/, node_modules/, dist/, .env, __pycache__/
.gitattributes                       # * text=auto eol=lf
```

**Structure Decision**: Web application layout with `backend/` and `frontend/` at the repo
root. The backend has exactly the four Clean Architecture projects the constitution names, plus
two test projects; there is no Application test project because the use cases are thin and
fully covered by the integration tests. The frontend is one Vite app organized by feature
(`records/`) with tests next to components. Compose, hooks and repo-wide config sit at the root.

### Key design notes

- **Request flow (POST)**: the endpoint binds the body as a `JsonElement`;
  `CreateRecordRequest.Read` turns it into a `RecordInput` plus errors for values of the wrong
  JSON type → `AddRecord` use case → `Record.Create(..., TimeProvider)`, merging both sets of
  errors → on errors, `Results.ValidationProblem(errors)` with every invalid field (FR-007); on
  success, `IRecordStore.AddAsync` then `201` with `RecordResponse`. A body that is not a JSON
  object gets `400` problem details.
- **Error shape**: `AddProblemDetails()`, `UseExceptionHandler()` and `UseStatusCodePages()`
  so every error, including 415 and unhandled 500s, returns `application/problem+json`
  without exception details outside Development. Binding failures (invalid JSON, 415) throw
  and `BadRequestExceptionHandler` answers them with problem details; a wrong JSON type such as
  `"year": "late 60s"` is a field error instead (above), so it never hides other invalid fields
  (contract cases 15–18).
- **Frontend data flow (Solid 2.0)**: `collection.ts` holds `records` (async `createMemo`)
  and `addRecord` (`action` generator that posts, then `refresh(records)` on success and returns
  `{ ok: true }` or `{ ok: false, errors }`). `AddRecordForm` awaits `addRecord`, shows
  per-field server errors through `<Field invalid>` + `<FieldError>`, keeps typed values on
  failure (uncontrolled inputs) and resets the form on success. A `createOptimistic(false)` flag
  drives the "Saving…" button state. `App` renders `<Errored>` → `<Loading>` →
  `<RecordList records={collection.records()} />` (T065), so a failed load keeps the form usable;
  `RecordList` renders the table with `<For keyed={r => r.id}>` and uses `<Show>` for the empty
  state, so an empty collection shows only the message, not an empty table. State is created
  inside `App` and passed by props (no module-scope state, no context needed for one screen).
- **Year input**: a text `Input` with `inputmode="numeric"`. A whole number is sent as a
  number; anything else is sent as typed, and the server rejects it with the year range together
  with every other invalid field (FR-007). The only client-side rules are native `required` /
  `maxlength`; all others come from the server so they are defined once.
- **Line breaks in notes** are displayed with `white-space: pre-line`.

## Complexity Tracking

No constitution violations; nothing to justify.
