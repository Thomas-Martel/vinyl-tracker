# Research: Add and View Vinyl Records

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md) | **Date**: 2026-12-03

Versions were checked against the NuGet and npm registries on 2026-12-03. Solid 2.0 and
`@ui-sdk/solid` APIs were checked against the docs and type definitions shipped in the published
packages (`solid-js@2.0.4` `CHEATSHEET.md`, `@solidjs/signals@2.0.4` types,
`@ui-sdk/solid@0.1.0-beta.24` `docs/`).

## R1. .NET version

- **Decision**: .NET 10 (LTS), SDK pinned with `global.json` to `10.0.x`; NuGet packages on their
  latest 10.x line (EF Core 10.0.15, Npgsql EF provider 10.0.4, Mvc.Testing 10.0.15).
- **Rationale**: .NET 10 is the current long-term-support release and the SDK already installed
  (10.0.201). .NET 11 shipped in November 2026 but is a standard-term release.
- **Alternatives considered**: .NET 11 (STS, would require a new SDK install and shorter
  support); .NET 8 (older LTS, ends support sooner).

## R2. API style

- **Decision**: ASP.NET Core Minimal APIs, two endpoints in one `RecordEndpoints` static class
  mapped under `/api/records`.
- **Rationale**: Part of ASP.NET Core, no controller ceremony, easy to test with
  `WebApplicationFactory`. Two endpoints don't justify MVC controllers (Principle V).
- **Alternatives considered**: MVC controllers (more structure than needed); FastEndpoints
  (extra dependency, Principle IV).

## R3. Validation

- **Decision**: Validation lives in the Domain: `Record.Create(...)` trims input and returns
  either a `Record` or a dictionary of field → error messages. The Api maps errors to
  `ValidationProblemDetails` (HTTP 400). Current year comes from the BCL `TimeProvider`.
- **Rationale**: Rules are business rules (Principle I) and testable without HTTP. No
  validation library needed (Principle IV). `TimeProvider` is built into .NET, so no custom
  clock interface (Principle V); tests use a small hand-written `TimeProvider` subclass.
- **Alternatives considered**: FluentValidation (dependency for ~6 rules); DataAnnotations on
  DTOs (puts rules in the Api layer; cannot express the "next year" bound cleanly);
  `Microsoft.Extensions.TimeProvider.Testing` (one more package for a 5-line fake).

## R4. Persistence

- **Decision**: EF Core 10 + Npgsql provider, `VinylTrackerDbContext` in Infrastructure used
  directly by a concrete `EfRecordStore` that implements the Application port `IRecordStore`
  (`AddAsync`, `ListNewestFirstAsync`). One initial migration `InitialCreate`. The Api applies
  pending migrations at startup (`Database.MigrateAsync()`).
- **Rationale**: Application cannot reference Infrastructure (Principle I), so it needs a port;
  the constitution permits a single-implementation interface at that boundary. The port has two
  specific methods, not a generic repository (Principle V). Startup migration makes
  `docker compose up` and each integration-test run self-contained; there is one API instance,
  so concurrent-migration risk does not apply.
- **Alternatives considered**: Application referencing EF Core's `DbContext` (breaks Principle
  I); generic `IRepository<T>` (forbidden by Principle V); EF migration bundle as a separate
  compose service (more moving parts for a single-instance app).

## R5. Identity and ordering

- **Decision**: `Id` is a `Guid` from `Guid.CreateVersion7()`; `AddedAt` is a UTC
  `DateTimeOffset` from `TimeProvider`. The list orders by `AddedAt` descending, then `Id`
  descending as a tie-breaker. Index on `added_at`.
- **Rationale**: FR-011 (newest first) needs a stable order even when two records share a
  timestamp; version-7 GUIDs are time-ordered, so the tie-break agrees with insertion order.
- **Alternatives considered**: Identity integer key (fine, but leaks record counts in URLs and
  makes ids guessable; no real benefit here).

## R6. Integration tests against real PostgreSQL (Principle III, IV justification)

- **Decision**: xUnit v3 + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`)
  + `Testcontainers.PostgreSql` 4.17.0. One PostgreSQL container per test run (assembly
  fixture), tables emptied before each test with `TRUNCATE records`.
- **Principle IV justification for Testcontainers**:
  - **What it replaces**: a hand-maintained test database: a compose service or local install,
    a fixed port, a connection string in config, manual start/stop, and cleanup scripts.
  - **Why the platform is insufficient**: .NET and ASP.NET Core have no way to start a
    throwaway PostgreSQL. The constitution forbids the EF InMemory provider and SQLite as
    substitutes, so a real server is required.
  - **Why not a few dozen lines of our own code**: starting a container, waiting until
    PostgreSQL accepts connections, mapping a random free port and guaranteeing cleanup on
    crash (Testcontainers' Ryuk reaper) is well over a few dozen lines and easy to get wrong.
  - **Cost**: one direct test-only package; requires Docker, which the project already
    requires for deployment. Not shipped in the application image.
- **Rationale**: Each run gets an isolated, version-matched PostgreSQL (same image tag as
  compose), so tests behave like production and never touch the collector's data.
- **Alternatives considered**: compose-managed `db-test` service (shared state, port
  conflicts, manual lifecycle); Respawn for resetting data (one table — `TRUNCATE` is enough);
  FluentAssertions (xUnit's `Assert` suffices, and recent versions have a commercial license).

## R7. Frontend framework usage (Solid 2.0)

- **Decision**: `solid-js@2.0.4` + `@solidjs/web@2.0.4`, Vite 8 with
  `@solidjs/vite-plugin@3.0.1`, TypeScript strict with `"jsxImportSource": "@solidjs/web"`.
  2.0 patterns used:
  - Loading the list: async computation `const records = createMemo(() => listRecords())`
    rendered inside `<Loading fallback=…>`; load failures in `<Errored>` (both in `App`, around
    the list only, so the form stays usable).
  - Saving: `const addRecord = action(function* (input) { … yield createRecord(input) …
    refresh(records) … })`. `action` returns a `Promise` of the generator's result, so the form
    awaits it to get field errors.
  - Saving indicator: `createOptimistic(false)` flag set inside the action (the cheatsheet's
    recommended "saving…" affordance; not `isPending`).
  - List rendering: `<For each={records()} keyed={r => r.id}>` inside a `<Show>` whose fallback
    is the empty state, so an empty collection shows the message instead of an empty table.
  - Imports from `solid-js` and `@solidjs/web` only; no `solid-js/web`, `solid-js/store`.
- **Not used (1.x patterns)**: `createResource`, `Suspense`, `ErrorBoundary`, `onMount`,
  `startTransition`, `batch`, `classList`, `splitProps`/`mergeProps`, `Context.Provider`.
- **Rationale**: These are the 2.0 replacements listed in Solid's own migration table. No
  optimistic store is needed: FR-014 is met by refreshing after a confirmed save (SC-004 allows
  1 second), which is simpler than reconciling optimistic rows (Principle V).
- **Alternatives considered**: `createOptimisticStore` with an immediate insert (more code,
  and showing a record before the server accepts it conflicts with "nothing is saved" on
  rejection); `@tanstack/solid-query` (dependency, and Solid 2.0 has async built in).

## R8. UI components (`@ui-sdk/solid`)

- **Decision**: `@ui-sdk/solid` + `@ui-sdk/core` pinned exactly to `0.1.0-beta.24`. Use `Field`,
  `FieldLabel`, `FieldError`, `FieldDescription`, `Input`, `Textarea`, `Select`
  (`items={["LP","EP","Single"]}` plus a "none" option), and `Button`. Components are unstyled;
  styling is one plain CSS file. Vite config sets `optimizeDeps.exclude: ["@ui-sdk/core"]`, as
  the ui-sdk installation docs require.
- **Rationale**: Named in the constitution. `Field` wires labels, `aria-describedby` and error
  messages, which covers FR-007 accessibly. Server errors are shown with
  `<Field invalid=…>` + `<FieldError>{state => serverError() || state.message}</FieldError>`,
  the documented pattern for server-side validation.
- **Risk**: the package is a beta; pin exact versions and upgrade deliberately.
- **Alternatives considered**: native elements only (loses accessible error wiring the
  constitution chose ui-sdk for); Tailwind (dependency, not needed for one form and one table).

## R9. Frontend testing

- **Decision**: Vitest 5 + jsdom. Components are rendered with `@solidjs/web`'s `render` into a
  container through a ~20-line test helper; tests drive the DOM with standard events and call
  `flush()` / `await` to settle. `fetch` is stubbed per test with `vi.stubGlobal`.
- **Rationale**: Minimal dependencies (Principle IV): two dev packages.
- **Alternatives considered**: `@solidjs/testing-library@1.0.0-rc.2` (the Solid 2 line is still
  a release candidate, plus `@testing-library/dom`); MSW for HTTP mocking (one endpoint pair
  doesn't need it); Playwright end-to-end (out of scope; the quickstart covers manual
  end-to-end checks).

## R10. Formatting, linting and type checking

- **Decision**: Backend: `dotnet format --verify-no-changes` and build with
  `TreatWarningsAsErrors` + built-in .NET analyzers (`Directory.Build.props`). Frontend:
  Biome (`@biomejs/biome`) for formatting and linting, `tsc --noEmit` for type checking.
- **Rationale**: Everything on the backend ships with the SDK. Biome is one package that
  replaces ESLint + Prettier and their plugins (Principle IV).
- **Alternatives considered**: ESLint + Prettier + typescript-eslint (5+ packages); no linter
  (constitution requires linting in hooks).

## R11. Git hooks (lefthook)

- **Decision**: `lefthook` as the only dev dependency of a private root `package.json`, with
  `"prepare": "lefthook install"` so `npm install` at the root installs the hooks. `lefthook.yml`:
  - **pre-commit** (parallel, staged-file globs): `dotnet format --verify-no-changes` on
    `*.cs`; `biome check` on staged frontend files; `tsc --noEmit` when `*.ts(x)` changed.
  - **pre-push**: `dotnet build` (warnings as errors), `dotnet test` (unit + integration;
    Docker must be running), `npm test` in `frontend/`.
- **Rationale**: Keeps commits fast and puts the slow, Docker-backed tests on push.
- **Alternatives considered**: Installing lefthook globally (not reproducible for other
  contributors); Husky (Node-only, more config); a dotnet local tool (lefthook has none).

## R12. Deployment (Docker Compose) and network exposure (FR-016)

- **Decision**: `docker-compose.yml` at the repo root with three services:
  - `db`: `postgres:18`, named volume `pgdata` (FR-013), healthcheck with `pg_isready`, no
    published port.
  - `api`: multi-stage build (`mcr.microsoft.com/dotnet/sdk:10.0` →
    `mcr.microsoft.com/dotnet/aspnet:10.0`), connection string from environment, starts after
    `db` is healthy, no published port.
  - `web`: multi-stage build (`node:22` build → `nginx:alpine`), serves the built frontend and
    reverse-proxies `/api/` to `api:8080`. Publishes `8080:80` on all interfaces so phones and
    laptops on the home network can reach it.
  - Secrets: `POSTGRES_PASSWORD` from a gitignored `.env`; `.env.example` committed.
- **Rationale**: One published port, same origin for UI and API (no CORS configuration), the
  database and API are never directly reachable. Binding on the LAN satisfies FR-016; nothing
  is opened to the internet (no tunnels or port forwarding). Postgres 18 is the current major.
- **Alternatives considered**: Serving the frontend from the API's `wwwroot` (couples the
  builds); publishing the API port (larger surface); binding to `127.0.0.1` only (contradicts
  the home-network clarification).

## R13. Request/response contract details

- **Decision**: JSON with camelCase names. `POST /api/records` returns `201 Created` with the
  created record in the body and no `Location` header (there is no single-record endpoint yet).
  Validation errors are RFC 9457 problem details with an `errors` object keyed by camelCase
  field name. A value of the wrong JSON type (e.g. a non-integer `year`) is reported as a field
  error together with every other invalid field; malformed JSON returns `400` problem details.
- **Rationale**: Consistent error shape (constitution, Technology Stack). Adding a
  `GET /api/records/{id}` only to fill a `Location` header would be a premature endpoint
  (Principle V).

All Technical Context unknowns are resolved; no `NEEDS CLARIFICATION` remains.
