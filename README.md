# Candidate Search

A candidate search feature built end to end: registration and login with JWT, a filterable, sortable and
paginated search API, and a React + TypeScript UI.

**Stack:** ASP.NET Core 8 Web API, EF Core, PostgreSQL, React 18 + TypeScript (Vite).
## Highlights



All processing is in PostgreSQL. Filtering, sorting and pagination are combined into one IQueryable. Searching thus

consists of `COUNT(*)` and a LIMIT/OFFSET page. There is no filtering or pagination in C#. The calling user is filtered out from searches (WHERE id <> @me) using the JWT sub claim as the id. Multiple education types can be selected. All variants of BTech (BTech, b.tech and B.Tech) convert to the same value. Users are not told which aspect of their login was incorrect. An incorrect password and an unknown email address both

result in the same 401 error and time taken. A dummy hash is checked if the email is unknown. The expiresIn value is the true exp value. Both are sourced from the same configuration. Consistent pagination. Sorting is also consistent (id is used as the final sort criterion). Nulls for last login and date of birth will always be last in the sorted output. Realistic testing. Integration tests spin up a temporary PostgreSQL container, and test the API against this. Unit

tests make assertions about the SQL that Entity Framework Core produces. Frontend features include: loading, API and network error recovery (with re-trying); 401 (logout and re-direction to

login); no results; and first and last page indicators. Filters, sorting and page are all included in URLs so that



## Run it

refreshing and sharing is possible.



.NET 8 SDK, Node 20+ and/or PostgreSQL 14+ (via Docker) are required.



```bash

cp .env.example .env # set POSTGRES_PASSWORD and JWT_SIGNING_KEY (32+ characters)

docker compose up --build # API on http://localhost:5080, Swagger at /swagger

```

Migrations and seeding are auto-applied.



### Option B: run the API locally



```bash

cd backend/CandidateSearch.Api

cp appsettings.Development.example.json appsettings.Development.json # edit the connection string and signing key

dotnet run # http://localhost:5080, Swagger at /swagger

```

appsettings.Development.json is ignored by Git. Environment variables (ConnectionStrings__Default and Jwt__SigningKey) or dotnet user-secrets can also be used. The API will not run without either of these.



Migrations. The initial migration is version-controlled. When set in development settings (Database:MigrateOnStartup=true) it is applied when the API starts. Manually applying migrations requires first installing the ‘dotnet-ef’ tool (globally) and then executing ‘dotnet ef database update’.



Seeding. Around 250 candidates (plus demo@example.com) are added to an initially-empty table if Database:Seed=true. All seeded users have the same password (Password@123).



### Frontend



```bash

cd frontend

npm install

npm run dev # http://localhost:5173, proxies /api to http://localhost:5080

```

Log in using demo@example.com and Password@123. Alternatively, click ‘Create one’ on the login screen.



## Tests



```bash

cd backend

dotnet test CandidateSearch.Tests

```



Integration tests (ApiIntegrationTests) spin up a temporary PostgreSQL container using Testcontainers. The genuine API is then started and tested via HTTP. Docker must be running. These tests verify:



- Duplicate emails generate 409. Poor passwords give 400. - Unknown emails and incorrect passwords both result in 401.

- `expiresIn` matches the token's `exp`

- a missing or malformed token returns 401

- expiresIn equals the token’s exp. - Absence or incorrectness of a token gives 401. - Users are never returned in their own search results.

- multi-value education filtering

- Multi-education type selection. - Non-logged-in candidates are filtered out by last login. - Page summary and final partial page.

- an invalid `sortBy` returns 400



- Incorrect sortBy criteria gives 400. Unit tests (QueryBuilderTests) utilise the genuine Npgsql provider to convert a search query. They then make assertions about the resulting SQL. This includes filtering out the caller, converting multi-education types to ANY or IN clauses and applying LIMIT and OFFSET. Default sorting is by created_at in descending order. Further tests are in place for education type parsing, age calculation (including for leap years) and password rules. No database is required.



## Design notes



A single table holds both user account and profile information. Fields are: id, email (unique, lower-cased), password_hash (BCrypt), name, date_of_birth, gender, location, education, created_at and last_login_at (nullable). Indexed fields are:

email (unique), education, gender, date_of_birth, created_at and last_login_at. CandidateQueryBuilder constructs IQueryable. CandidateSearchService executes the count and page. Only post-paginated data is memory-mapped so that date of birth can be converted to age.



## Assumptions where the brief was ambiguous



Design assumptions (to clarify ambiguities in the brief) Age is based on date of birth and so never becomes outdated. minAge and maxAge therefore define a date of birth range.

(age >= n identifies people born on or before today minus n years). Candidates without a date of birth cannot satisfy an Education type. Whilst the brief’s URL references BTech, its SQL refers to 'B.Tech'. Input education types are compared,

regardless of case, and with dots and spaces ignored. They are then converted to the standard storage format. Unknown education types are retained but do not match any values. Gender can be Male, Female or Other (input is case-insensitive). Invalid genders produce 400. Location is searched for (ILIKE) in a case-insensitive manner. Percent (%) and underscore (_) symbols are escaped. Date criteria are inclusive and operate in UTC. For example, createdTo=2026-09-22 will include all records for the Candidates who have never logged in (last_login_at IS NULL) do not match lastLoginFrom or lastLoginTo. If there is no

last login filter, such candidates are displayed as normal. They are always listed last in sorted lastLoginAt order (both ascending and descending). sortBy can be: createdAt, lastLoginAt or age. sortOrder can be asc or desc with a default of desc. If neither is

provided then sorting is by createdAt in descending order. Incorrect inputs produce a 400 error containing ValidationProblemDetails. These include pageSize exceeding 100, minAge greater than maxAge, a from date later than a to date and an unrecognised sortBy criterion, amongst others.

During registration, users can optionally enter name, dateOfBirth, gender and location. Seeded and registered users thus

have similar profiles. Passwords must incorporate uppercase letters, lowercase letters, numbers and symbols (maximum length 72 bytes due to BCrypt constraints). Email addresses are not available through the search API. Missing functionality includes: refresh tokens and login rate limiting.



## Time spent



Generally around 16.25 hours were spent within the 24-hour period.



| Area | Hours |

|---|---|

Reading brief, clarifying points, defining schema and API 2.5 Database schema, EF Core modelling and migration 1.5

| Registration, login and JWT authentication | 2.0 |

| Search endpoint: filters, sorting, pagination, validation | 3.0 |

Search API – filtering, sorting, pagination and validation 3.0 React and Typescript frontend, API and state handling 3.0



## What I would do next

Include refresh tokens together with refresh token rotation. Limit login requests. Create a pg_trgm index to maintain efficient location 'contains’ searching for large tables. Have a lookup table and API endpoint providing education type options. This would ensure the frontend and API access the Implement frontend component testing. Also conduct browser end-to-end testing (using Playwright) for the login and search Automate execution of unit and integration tests via a GitHub Actions process on each code push. Transition to keyset pagination for extremely deep pages.



