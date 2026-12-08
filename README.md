# Candidate Search

ASP.NET Core 8 Web API + PostgreSQL (EF Core) + React/TypeScript (Vite).

```
backend/CandidateSearch.Api     API, EF Core model, migration, seed data
backend/CandidateSearch.Tests   xUnit tests for the query building
frontend/                       React + TypeScript UI
docker-compose.yml              PostgreSQL + API
```

## Run it

Prerequisites: .NET 8 SDK, Node 20+, PostgreSQL 14+ (or Docker).

### Option A: Docker for the database and API

```bash
cp .env.example .env          # set POSTGRES_PASSWORD and JWT_SIGNING_KEY
docker compose up --build     # API on http://localhost:5080 (Swagger at /swagger)
```
Migrations and seed data run automatically in this mode.

### Option B: run the API locally

```bash
cd backend/CandidateSearch.Api
cp appsettings.Development.example.json appsettings.Development.json   # edit the connection string and signing key
dotnet run                                                              # http://localhost:5080, Swagger at /swagger
```
`appsettings.Development.json` is git-ignored. Alternatively use environment variables
(`ConnectionStrings__Default`, `Jwt__SigningKey`) or `dotnet user-secrets`.

**Migrations.** The initial migration is committed. With `Database:MigrateOnStartup=true` (set in the
example dev settings) it is applied on startup. To apply it by hand:
`dotnet tool install -g dotnet-ef` then `dotnet ef database update`.

**Seed data.** With `Database:Seed=true`, ~250 candidates plus `demo@example.com` are inserted when
the table is empty. Every seeded password is `Password@123`.

### Frontend

```bash
cd frontend
npm install
npm run dev        # http://localhost:5173, proxies /api to http://localhost:5080
```
Sign in as `demo@example.com` / `Password@123`, or use "Create an account" on the login screen.

### Tests

```bash
cd backend && dotnet test CandidateSearch.Tests
```
They translate the search query with the real Npgsql provider and assert on the generated SQL
(exclusion of the caller, `ANY`/`IN` for education, `LIMIT`/`OFFSET`, default `created_at DESC`),
plus unit tests for education parsing, age calculation and the password policy. No database needed.

## Design notes

**Schema.** One `candidates` table is both the account and the profile: `id`, `email` (unique, lower-cased),
`password_hash` (BCrypt), `name`, `date_of_birth`, `gender`, `location`, `education`, `created_at`,
`last_login_at` (nullable). Indexes on email (unique), education, gender, date_of_birth, created_at, last_login_at.

**Everything runs in PostgreSQL.** `CandidateQueryBuilder` only composes `IQueryable`. A search is two
statements: `COUNT(*)` with the filters, then the sorted `LIMIT/OFFSET` page. The caller is excluded with
`WHERE id <> @me`, where `@me` comes from the JWT `sub` claim.

## Assumptions where the brief was ambiguous

- **Age is stored as date of birth**, so it never goes stale. `minAge/maxAge` become a date-of-birth range
  (`age >= n` means born on or before today minus n years). Candidates with no date of birth never match an age filter.
- **Education spelling.** The brief's URL says `BTech` but its SQL says `'B.Tech'`. Incoming values are matched
  ignoring case, dots and spaces, then mapped to the canonical stored value, so `BTech`, `b.tech` and `B.Tech`
  all work. Unknown values are kept and match nothing. The list is one `= ANY(array)` predicate.
- **Gender** is one of Male, Female, Other (case-insensitive on input). An invalid gender is a 400.
- **Location** is a case-insensitive "contains" match (`ILIKE`, with `%`/`_` escaped).
- **Date filters** are inclusive and use UTC days. `createdTo=2026-09-22` includes everything on the 22nd.
- **Never-logged-in candidates** (`last_login_at IS NULL`) do not match `lastLoginFrom/To`. With no last-login
  filter they appear normally, and sorting by `lastLoginAt` puts them last in both directions (same for missing DOB when sorting by age).
- **Sorting.** `sortBy` is `createdAt | lastLoginAt | age`; `sortOrder` is `asc | desc` and defaults to `desc`.
  `id` is the final tiebreaker so pages don't shuffle.
- **Validation.** Bad params return 400 `ValidationProblemDetails`: `pageSize` over 100, `minAge > maxAge`,
  from-date after to-date, unknown `sortBy`, and so on.
- **Registration** accepts optional profile fields (name, dateOfBirth, gender, location, education) so seeded
  and real candidates look alike. Passwords need 8+ characters with upper, lower, digit and symbol (max 72 bytes, a BCrypt limit).
- **Emails are not exposed** by the search API.
- **Not done:** refresh tokens, debounced search-as-you-type. The filter state is synced to the URL query string.

## Time spent / what I'd do next

_Fill in before submitting: how long you actually spent, and what you'd do next._
Suggestions: refresh tokens, rate-limiting login, `pg_trgm` index for the location search, integration tests
against a real PostgreSQL container, frontend component tests.
