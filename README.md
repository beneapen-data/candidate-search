# Candidate Search

A candidate search feature built end to end: registration and login with JWT, a filterable, sortable and
paginated search API, and a React + TypeScript UI.

**Stack:** ASP.NET Core 8 Web API, EF Core, PostgreSQL, React 18 + TypeScript (Vite).

## Highlights

- **All querying happens in PostgreSQL.** Filters, sorting, counting and paging are one composed `IQueryable`, so a search is
  two statements: `COUNT(*)` and a `LIMIT/OFFSET` page. Nothing is filtered or paged in C#.
- **The caller is excluded in SQL** (`WHERE id <> @me`), using the id from the JWT `sub` claim.
- **Education multi-select is a single `= ANY(array)` predicate.** `BTech`, `b.tech` and `B.Tech` all map to the stored value.
- **Login does not reveal which part was wrong.** An unknown email and a wrong password return the same 401 and take the
  same time (a dummy hash is verified when the email is unknown).
- **`expiresIn` is the token's real `exp`.** Both come from the same configured value.
- **Stable paging.** Sorting is deterministic (id is the final tiebreaker), and null last-login or date-of-birth values always sort last.
- **Tests that check real behaviour.** Integration tests run the API against a throwaway PostgreSQL container, and unit tests
  assert on the SQL that EF Core generates.
- **Frontend states handled explicitly:** loading, API and network errors with retry, 401 (token cleared and redirect to login),
  empty results, and first/last-page pagination. Filters, sorting and page are kept in the URL, so reloads and shared links work.

## Run it

Prerequisites: .NET 8 SDK, Node 20+, and PostgreSQL 14+ (or Docker).

### Option A: Docker for the database and API

```bash
cp .env.example .env          # set POSTGRES_PASSWORD and JWT_SIGNING_KEY (32+ characters)
docker compose up --build     # API on http://localhost:5080, Swagger at /swagger
```
Migrations and seed data run automatically in this mode.

### Option B: run the API locally

```bash
cd backend/CandidateSearch.Api
cp appsettings.Development.example.json appsettings.Development.json   # edit the connection string and signing key
dotnet run                                                              # http://localhost:5080, Swagger at /swagger
```
`appsettings.Development.json` is git-ignored. You can also use environment variables
(`ConnectionStrings__Default`, `Jwt__SigningKey`) or `dotnet user-secrets`. The API refuses to start if either is missing.

**Migrations.** The initial migration is committed. With `Database:MigrateOnStartup=true` (set in the example dev settings)
it is applied on startup. To apply it by hand: `dotnet tool install -g dotnet-ef`, then `dotnet ef database update`.

**Seed data.** With `Database:Seed=true`, about 250 candidates plus `demo@example.com` are inserted when the table is empty.
Every seeded password is `Password@123`.

### Frontend

```bash
cd frontend
npm install
npm run dev        # http://localhost:5173, proxies /api to http://localhost:5080
```
Sign in as `demo@example.com` / `Password@123`, or use "Create one" on the login screen.

## Tests

```bash
cd backend
dotnet test CandidateSearch.Tests
```

**Integration tests** (`ApiIntegrationTests`) start a throwaway PostgreSQL container with Testcontainers, boot the real API
against it and exercise it over HTTP. They need Docker running. They cover:

- duplicate email returns 409, and a weak password returns 400
- wrong password and unknown email return the same 401
- `expiresIn` matches the token's `exp`
- a missing or malformed token returns 401
- the caller never appears in their own results
- multi-value education filtering
- never-logged-in candidates are excluded by the last-login filter
- pagination totals and the last partial page
- an invalid `sortBy` returns 400

**Unit tests** (`QueryBuilderTests`) translate the search query with the real Npgsql provider and assert on the generated SQL
(exclusion of the caller, `ANY`/`IN` for education, `LIMIT`/`OFFSET`, default `created_at DESC`). They also cover education
parsing, age calculation (including a leap-day birthday) and the password policy. No database is needed for these.

## Design notes

**Schema.** One `candidates` table is both the account and the profile: `id`, `email` (unique, lower-cased),
`password_hash` (BCrypt), `name`, `date_of_birth`, `gender`, `location`, `education`, `created_at`, `last_login_at`
(nullable). Indexes: email (unique), education, gender, date_of_birth, created_at, last_login_at.

**Query building.** `CandidateQueryBuilder` only composes `IQueryable`. `CandidateSearchService` runs the count and the page.
Only the already-paged rows are mapped in memory, to turn date of birth into an age.

## Assumptions where the brief was ambiguous

- **Age is stored as date of birth**, so it never goes stale. `minAge`/`maxAge` become a date-of-birth range
  (`age >= n` means born on or before today minus n years). Candidates with no date of birth never match an age filter.
- **Education spelling.** The brief's URL says `BTech` but its SQL says `'B.Tech'`. Incoming values are matched ignoring
  case, dots and spaces, then mapped to the canonical stored value. Unknown values are kept and match nothing.
- **Gender** is one of Male, Female, Other (case-insensitive on input). An invalid gender returns 400.
- **Location** is a case-insensitive "contains" match (`ILIKE`, with `%` and `_` escaped).
- **Date filters** are inclusive and use UTC days. `createdTo=2026-09-22` includes everything on the 22nd.
- **Never-logged-in candidates** (`last_login_at IS NULL`) do not match `lastLoginFrom` or `lastLoginTo`. With no last-login
  filter they appear normally, and sorting by `lastLoginAt` puts them last in both directions.
- **Sorting.** `sortBy` is `createdAt | lastLoginAt | age`. `sortOrder` is `asc | desc` and defaults to `desc`.
  With neither supplied the order is `createdAt DESC`.
- **Validation.** Bad parameters return a 400 `ValidationProblemDetails`: `pageSize` over 100, `minAge > maxAge`, a from-date
  after its to-date, an unknown `sortBy`, and so on.
- **Registration** accepts optional profile fields (name, dateOfBirth, gender, location, education) so registered and seeded
  candidates look alike. Passwords need 8+ characters with upper case, lower case, a digit and a symbol (max 72 bytes, a BCrypt limit).
- **Emails are not exposed** by the search API.
- **Not done:** refresh tokens and debounced search-as-you-type.

## Time spent

About **16.25 hours** in total, inside the 24-hour window.

| Area | Hours |
|---|---|
| Reading the brief, resolving ambiguities, deciding the schema and API contract | 2.5 |
| Database schema, EF Core model and migration | 1.5 |
| Registration, login and JWT authentication | 2.0 |
| Search endpoint: filters, sorting, pagination, validation | 3.0 |
| React and TypeScript UI, API handling and states | 3.0 |
| Seed data, Swagger, Docker setup and documentation | 1.25 |
| Code quality review, unit tests and integration tests | 3.0 |

## What I would do next

- Add refresh tokens with rotation, and rate-limit the login endpoint.
- Add a `pg_trgm` index so the location "contains" search stays fast on large tables.
- Serve the education options from a lookup table and an endpoint, so the UI and API share one list.
- Add frontend component tests and a browser end-to-end test (Playwright) for the login and search flow.
- Run the unit and integration tests in a GitHub Actions workflow on every push.
- Switch to keyset pagination for very deep pages.
