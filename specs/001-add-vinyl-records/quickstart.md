# Quickstart: Add and View Vinyl Records

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md) | **API**: [contracts/records-api.md](contracts/records-api.md)

How to run the feature and check that it works end to end.

## Prerequisites

- Docker Desktop (or Docker Engine) with Compose v2, running.
- For development and tests: .NET SDK 10.0.x and Node.js 22 with npm.

## 1. First-time setup

```bash
cp .env.example .env          # then set POSTGRES_PASSWORD in .env
npm install                   # root: installs lefthook and the git hooks
npm --prefix frontend install
```

## 2. Run the whole app

```bash
docker compose up --build
```

Expected: `db` becomes healthy, `api` logs that migrations were applied and it is listening,
`web` starts. Open `http://localhost:8080`, or `http://<this-computer's-LAN-IP>:8080` from a
phone or laptop on the same home network (FR-016).

## 3. Automated tests

```bash
(cd backend && dotnet test)   # Domain unit tests + API integration tests (starts a PostgreSQL container)
                              # run inside backend/ so backend/global.json selects the test runner
npm --prefix frontend test    # Vitest component tests
```

Expected: all pass. Integration tests need Docker running; they never touch the `pgdata`
volume used by `docker compose`.

## 4. Manual end-to-end checks

Run against `docker compose up` in a browser.

| # | Steps | Expected | Spec |
|---|-------|----------|------|
| 1 | Open the app with an empty database | Empty-collection message and the add form | FR-012, US2-3 |
| 2 | Add Miles Davis / Kind of Blue / 1959 / LP / US / CL 1355 / "Original mono pressing" | Record appears at top of the list within 1 s, all values shown | US1-1, FR-014, SC-004 |
| 3 | Add a record with only artist and title | Saved; other columns empty | US1-2 |
| 4 | Submit with artist blank (or only spaces) | Not saved; "Artist is required." on the artist field; other typed values remain | US1-3, FR-007 |
| 5 | Enter year 1820, then "late 60s" | Not saved; message shows the accepted year range | US1-4, edge cases |
| 6 | Add the same artist and title again | Both copies listed | US1-5, FR-009 |
| 7 | Add a record with "Björk", and a note with two lines | Shown exactly as entered, line break preserved | edge cases |
| 8 | `docker compose down` then `docker compose up`, reload | All records still listed with the same values, newest first | FR-013, SC-002, US2-2 |
| 9 | `docker compose stop api`, submit a valid record | Error message shown; form keeps values; after `docker compose start api` nothing partial was saved | edge cases |
| 10 | From another device on the LAN, open the app | Same collection is shown | FR-016 |

### Measurement: SC-004 (new record visible within 1 s)

Measured 2026-12-04 on `docker compose up --build` (Docker Desktop, Windows 11, Chrome 158, same
machine), from pressing "Add record" until the new row is first in the list:

| Step | Time after the click |
|------|----------------------|
| `POST /api/records` | 2 → 43 ms |
| `GET /api/records` (list refresh) | 45 → 71 ms |
| New record visible at the top of the list | **81 ms** (target: ≤ 1,000 ms) |

### Measurement: SC-005 (5,000 records listed within 2 s)

Measured 2026-12-04, same setup as above, on a separate Compose project with 5,000 records
seeded through `POST /api/records` (all `201`). Time from navigation start until all 5,000 rows
are in the table, three cold page loads:

| Run | `GET /api/records` (1.1 MB) | All rows rendered |
|-----|-----------------------------|-------------------|
| 1 | 133 ms | 1,809 ms |
| 2 | 135 ms | 1,063 ms |
| 3 | 79 ms | 1,409 ms |

Passes (target ≤ 2,000 ms), but with little margin: nearly all of the time is building the
table's DOM, not the request. Revisit (e.g. paging or windowed rendering) if collections grow
well beyond 5,000 records or the target device is slower.

### Result: checks 9 and 10

- **Check 9** (2026-12-04): with `api` stopped, saving showed "The record could not be saved.
  Please try again.", kept every typed value and re-enabled the button; the database still
  held exactly the records it had before (nothing partial). After `docker compose start api`,
  pressing Add record again saved the same values.
- **Check 10** (2026-12-04): `docker compose config` publishes only `web` (`8080:80`); `db` and
  `api` publish nothing. From the host's LAN address (`http://<LAN-IP>:8080`) the page and
  `GET /api/records` answer `200`; the API and database ports are not reachable. On
  2026-12-05 the collector opened the app from a phone on the same home network: the page
  loaded. If a device cannot reach it, allow inbound TCP 8080 on the host firewall for the
  private network only.

## 5. API smoke check (optional)

```bash
curl -s http://localhost:8080/api/records
curl -s -X POST http://localhost:8080/api/records \
  -H "Content-Type: application/json" \
  -d '{"artist":"Miles Davis","title":"Kind of Blue","year":1959,"format":"LP"}'
curl -s -X POST http://localhost:8080/api/records \
  -H "Content-Type: application/json" -d '{"title":"No artist","year":1820}'
```

Expected: `200` list, `201` created record, `400` problem details with `artist` and `year`
errors. Shapes are defined in [contracts/records-api.md](contracts/records-api.md).

## 6. Hooks

```bash
git commit   # pre-commit: dotnet format check, Biome, tsc
git push     # pre-push: build, all backend and frontend tests
```

A failing hook blocks the commit or push; it must not be bypassed with `--no-verify`.
