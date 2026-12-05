# Vinyl Tracker

A small web app for keeping track of a vinyl record collection. Add a record with its artist,
title, release year, format (LP, EP or Single), country, catalog number and a note, and see the
whole collection as a list, newest first.

It is built for one collector on a home network: there is no sign-in, and it is meant to be
reached from your own devices on that network (phone, laptop), not from the internet.

- **Backend**: ASP.NET Core (.NET 10) Web API with EF Core, in `backend/`
- **Frontend**: Solid 2.0 + TypeScript + `@ui-sdk/solid`, in `frontend/`
- **Database**: PostgreSQL
- **Deployment**: Docker Compose; only the web app is published, on port 8080

## Prerequisites

- Docker Desktop (or Docker Engine) with Compose v2
- For development and tests: .NET SDK 10.0.x and Node.js 22 with npm

## Run it

```bash
cp .env.example .env          # then set POSTGRES_PASSWORD in .env
npm install                   # installs lefthook and the git hooks
docker compose up --build
```

Open <http://localhost:8080>, or `http://<this-computer's-LAN-IP>:8080` from another device on
the same network. Your collection is kept in the `pgdata` Docker volume, so it survives
`docker compose down` and restarts (`docker compose down -v` deletes it).

## Develop

```bash
npm --prefix frontend install
(cd backend && dotnet run --project src/VinylTracker.Api)   # API on http://localhost:5000
npm --prefix frontend run dev                                # Vite; proxies /api to the API
```

The API needs a database: set `ConnectionStrings__Records`, or start just the `db` service
with Compose and point the connection string at it.

## Test

```bash
(cd backend && dotnet test)          # domain unit tests + API integration tests
npm --prefix frontend test           # component tests (Vitest)
npm --prefix frontend run check      # Biome lint and format
npm --prefix frontend run typecheck  # tsc
```

Run the backend tests from `backend/`, where `global.json` selects the test runner. The API
integration tests start their own throwaway PostgreSQL container, so Docker must be running;
they never touch your collection.

Git hooks (lefthook) run the format, lint and type checks before each commit, and the build and
all tests before each push. Don't bypass them with `--no-verify`.

## More

- Feature spec, design and API contract: [`specs/001-add-vinyl-records/`](specs/001-add-vinyl-records/)
- End-to-end checks and measured results: [`specs/001-add-vinyl-records/quickstart.md`](specs/001-add-vinyl-records/quickstart.md)
- Project principles: [`.specify/memory/constitution.md`](.specify/memory/constitution.md)
