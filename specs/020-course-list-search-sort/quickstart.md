# Quickstart: Course List Search and Sort (020)

## Prerequisites

- Local services running: `docker compose up -d` (PostgreSQL with `unaccent`, Redis, RustFS, Mailpit).
- The API and the web app running (`dotnet run --project src/EducationPlatform.Api`;
  `npm run dev` in `frontend/education-platform-web`). The API applies `AddUnaccentExtension` on start.
- Sample data:
  - a teacher whose display name has diacritics, for example "Ștefan Ionescu"
  - another teacher named "Ana Popescu"
  - courses titled "Sănătate publică", "Algebra 50% off" and "Intro_101"
  - at least 12 courses created on different days, some Published, one Draft that a student is not
    enrolled in

## Automated checks

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj --filter "FullyQualifiedName~CourseRepositoryTests|FullyQualifiedName~CatalogReadRepositoryTests"
```

From `frontend/education-platform-web`: `npm run lint`, `npm run build`, `npm test`.

## Scenarios

### S1. Search by title or teacher, ignoring case and accents (US1, FR-003)

1. As an Admin on `/courses`, type `stefan`. Courses taught by "Ștefan Ionescu" are listed.
2. Type `SANATATE`. "Sănătate publică" is listed.
3. Type `Ștefan`. The same courses as step 1 are listed.
4. Type `50%`. Only "Algebra 50% off" is listed. Type `_`. Only "Intro_101" is listed.
5. The address shows `?search=…`. Reloading keeps the search and the results.

### S2. A search reveals nothing hidden (FR-005, SC-004)

1. As a Student, search for the Draft course's exact title. It is not listed, and "No courses match your
   search" is shown with Clear search.
2. As a Teacher, search for another teacher's name. None of that teacher's courses are listed.

### S3. Order by creation date (US2, FR-008, FR-010)

1. On `/courses` with no `sort` in the address, the newest course is first.
2. Choose "Oldest first". The address gets `sort=oldest`, `page` is removed, and the oldest course is
   first.
3. Page through to the end. Every course appears exactly once.
4. Search and Oldest first together list only matching courses, oldest first.

### S4. Catalog (US3, FR-002, FR-009)

1. Signed out, open `/catalog`. The order is "Next session" and the note says so.
2. Type `popescu`. Only Published courses by "Ana Popescu" are listed.
3. Choose "Newest first". The note changes, and the order follows creation date.
4. Open `/catalog?sort=bogus`. The page uses Next session and the request has no `sort`.

### S5. Bad input at the API (contracts)

- `GET /api/courses?sort=popular` → 400.
- `GET /api/catalog/courses?search=<201 characters>` → 400.
- Open `/courses?search=<201 characters>`. The box shows the first 200, and the list loads without an
  error.

### S6. Speed (SC-001, SC-002)

1. Seed 5,000 courses spread over 50 teachers. A throwaway script against the local database is enough;
   remove the rows afterwards.
2. As an Admin, search `/courses` for part of a teacher's name and part of a title, and note how long the
   list takes to change after you stop typing. Each must be under 1 second (SC-002). Do the same on
   `/catalog`.
3. Find a known course by part of its title in under 10 seconds from opening the page (SC-001).
4. Record the timings in the Notes section of tasks.md. If a search is slow, add the trigram index
   described in research.md R7.
