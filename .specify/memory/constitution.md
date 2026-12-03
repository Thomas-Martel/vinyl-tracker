<!--
Sync Impact Report
==================
Version change: (unversioned template) → 1.0.0
Bump rationale: Initial ratification; all placeholders replaced with concrete governance.

Modified principles (template slot → adopted title):
  - [PRINCIPLE_1_NAME] → I. Clean Architecture
  - [PRINCIPLE_2_NAME] → II. Test-First (NON-NEGOTIABLE)
  - [PRINCIPLE_3_NAME] → III. Every Endpoint Has Integration Tests
  - [PRINCIPLE_4_NAME] → IV. Minimal Dependencies
  - [PRINCIPLE_5_NAME] → V. No Premature Abstractions

Added sections:
  - Technology Stack & Architecture Constraints (was [SECTION_2_NAME])
  - Development Workflow & Quality Gates (was [SECTION_3_NAME])
  - Governance (filled)

Removed sections: none

Templates reviewed (read at runtime, not modified by this command):
  - .specify/templates/plan-template.md (Constitution Check gate reads this file)
  - .specify/templates/spec-template.md
  - .specify/templates/tasks-template.md

Deferred TODOs: none
-->

# Vinyl Tracker Constitution

## Core Principles

### I. Clean Architecture

The backend MUST follow Clean Architecture with the dependency rule pointing inward:

- **Domain**: entities, value objects and domain rules. MUST NOT reference EF Core, ASP.NET Core,
  HTTP clients or any other infrastructure package.
- **Application**: use cases and the ports they need. Depends only on Domain.
- **Infrastructure**: EF Core `DbContext`, migrations, PostgreSQL access, the Discogs API client.
  Implements Application ports.
- **Api**: ASP.NET Core Web API host, endpoints, request/response DTOs, composition root.

Inner layers MUST NOT reference outer layers; violations are caught by project references (a
Domain or Application project that references Infrastructure or Api fails review). Domain
entities MUST NOT be returned directly from endpoints; endpoints expose DTOs.

Rationale: keeps business rules about a record collection testable and independent of the
database and of Discogs.

### II. Test-First (NON-NEGOTIABLE)

All production code, backend and frontend, MUST be written test-first:

- Write the test → run it and see it fail for the expected reason → implement the minimum to pass
  → refactor with tests green.
- A change to behavior without a preceding failing test MUST NOT be merged.
- Bug fixes MUST start with a test that reproduces the bug.

Rationale: tests written first define the behavior being built and prevent untested code paths.

### III. Every Endpoint Has Integration Tests

Every REST endpoint MUST have integration tests before it is considered done:

- Tests MUST exercise the endpoint over HTTP through the real ASP.NET Core pipeline
  (`WebApplicationFactory` or equivalent), including routing, model binding, validation,
  serialization and persistence.
- Tests MUST run against a real PostgreSQL instance. The EF Core InMemory provider and SQLite
  MUST NOT substitute for PostgreSQL.
- Each endpoint MUST cover at least its success path and each documented error response
  (e.g., 400 validation, 404 not found).
- The Discogs API MUST NOT be called from automated tests; it is faked at the HTTP boundary.

Rationale: endpoints are the contract with the frontend; integration tests verify the contract
as it actually runs.

### IV. Minimal Dependencies

Every third-party package (NuGet or npm) MUST be justified:

- Prefer the .NET base class library, ASP.NET Core, EF Core and the Solid/ui-sdk platform over
  adding a package.
- A new dependency MUST be justified in the feature plan (what it replaces, why the platform is
  insufficient) and is rejected if a few dozen lines of code would do.
- Unused dependencies MUST be removed.

Rationale: fewer dependencies mean a smaller attack surface, fewer upgrades and less to learn.

### V. No Premature Abstractions

Build for the requirements in the current spec, not hypothetical future ones:

- An interface MUST NOT be introduced with a single implementation unless it is an Application
  port at an architectural boundary (e.g., Discogs client, clock) needed for testing.
- No generic repository or unit-of-work wrapping EF Core; `DbContext` is used directly in
  Infrastructure.
- No base classes, factories, plugin points or configuration options without at least two
  concrete current uses.
- Duplication is preferred over the wrong abstraction; extract only on the third occurrence.

Rationale: Clean Architecture sets the layers; inside them, the simplest code that passes the
tests wins.

## Technology Stack & Architecture Constraints

- **Repository**: one repository (monorepo) containing backend, frontend, tests and deployment
  files.
- **Backend**: C# on ASP.NET Core Web API, Entity Framework Core for data access, organized per
  Principle I.
- **Database**: PostgreSQL. Schema changes MUST go through EF Core migrations committed to the
  repository; no manual schema edits.
- **Frontend**: Solid 2.0 with TypeScript (strict mode) and UI-SDK by Vercel (@ui-sdk/solid) for UI components. Plain
  JavaScript source files MUST NOT be added.
- **Communication**: the frontend talks to the backend only over REST (JSON over HTTP) using
  resource-oriented URLs, standard HTTP methods and status codes. Errors MUST use a consistent
  problem-details shape.
- **External API**: Discogs API is accessed only from the backend Infrastructure layer. Discogs
  credentials MUST come from configuration/environment and MUST NOT be committed. The client
  MUST respect Discogs rate limits.
- **Deployment**: Docker Compose is the deployment unit; `docker compose up` MUST start the
  backend, frontend and PostgreSQL. Secrets are supplied via environment, never baked into
  images.

## Development Workflow & Quality Gates

- **Git hooks**: lefthook MUST be configured in the repository and run formatting, linting,
  type checking and fast tests on commit/push. Hooks MUST NOT be bypassed (`--no-verify`)
  for changes that are merged.
- **Gates before merge**:
  1. All backend and frontend tests pass, including endpoint integration tests (Principle III).
  2. Build, lint and type checks pass with no new warnings.
  3. Test-first evidence: tests are present for every behavior change (Principle II).
  4. Any new dependency or abstraction is justified in the plan (Principles IV and V).
- **Spec Kit flow**: features go through specify → plan → tasks → implement. The plan's
  Constitution Check MUST pass, or each violation MUST be recorded with justification in the
  plan's Complexity Tracking table.

## Governance

This constitution supersedes other practices and conventions in this repository. Where a
guidance file conflicts with it, the constitution wins.

- **Amendments**: proposed via `/speckit-constitution`, recorded in this file with an updated
  version and date, and committed in a dedicated commit. Amendments that change a principle
  MUST note any code or plans that need to migrate.
- **Versioning**: semantic versioning.
  - MAJOR: a principle removed or redefined in a backward-incompatible way.
  - MINOR: a principle or section added, or guidance materially expanded.
  - PATCH: clarifications and wording fixes with no change in meaning.
- **Compliance**: every plan runs the Constitution Check; every review verifies the gates in
  Development Workflow & Quality Gates. Unjustified complexity is grounds for rejecting a
  change.

**Version**: 1.0.0 | **Ratified**: 2026-12-03 | **Last Amended**: 2026-12-03
