# Data Model: Course List Search and Sort (020)

This feature stores nothing new. It adds query inputs, two order enums, one row field, and a database
extension.

## Database

| Change | Detail |
|--------|--------|
| Extension `unaccent` | Declared with `modelBuilder.HasPostgresExtension("unaccent")` in `EducationPlatformDbContext` and created by the migration `AddUnaccentExtension` (`CREATE EXTENSION IF NOT EXISTS unaccent`). `Down` drops it. No table, column or index changes. |

Existing data needs no backfill. The API applies the migration on start (`DatabaseMigrator`).

## Read fields (existing, unchanged)

| Source | Field | Used for |
|--------|-------|----------|
| `Course` | `Title` (required, ≤ 200) | Search |
| `Course` | `TeacherId` | Matching the teacher's display name |
| `Course` | `CreatedAt` | Newest and Oldest orders |
| `Course` | `Id` | Final tiebreaker in every order |
| `ApplicationUser` (`AspNetUsers`) | `DisplayName` (nullable) | Search. Null or empty never matches. `Email` and `UserName` are never searched. |

## Application query models

### CourseListFilter (existing, `Application/Courses/Models/`, MODIFIED)

| Field | Type | Rules |
|-------|------|-------|
| `Search` | `string?` | Trimmed by the handler; null when blank; at most 200 characters (validator). Matches title **or** teacher display name, "contains", ignoring letter case and accents. `%`, `_` and `\` are literal. |
| `Status` | `CourseStatus?` | Unchanged (016) |
| `TeacherId` | `Guid?` | Unchanged (016) |
| `Sort` | `CourseListSort` | NEW. Defaults to `Newest`. |

`CourseListFilter.None` keeps `Sort = Newest`.

### CourseListSort (NEW enum, `Application/Courses/Models/`)

| Value | Number | Order |
|-------|--------|-------|
| `Newest` | 1 | `CreatedAt` descending, then `Id` ascending (today's order) |
| `Oldest` | 2 | `CreatedAt` ascending, then `Id` ascending |

### GetCoursesQuery (MODIFIED)

Adds `CourseListSort Sort = CourseListSort.Newest`. The validator adds `Sort` must be a defined value.
The other rules are unchanged.

### CatalogListFilter (NEW record, `Application/Catalog/Models/`)

| Field | Type | Rules |
|-------|------|-------|
| `Search` | `string?` | Same rules as `CourseListFilter.Search` |
| `Sort` | `CatalogSort` | Defaults to `NextSession` |

### CatalogSort (NEW enum, `Application/Catalog/Models/`)

| Value | Number | Order |
|-------|--------|-------|
| `NextSession` | 1 | Courses with an upcoming session first, by `NextSessionStartsAt`; then the rest; then `Title`; then `Id` (006 FR-004, unchanged) |
| `Newest` | 2 | `CreatedAt` descending, then `Id` |
| `Oldest` | 3 | `CreatedAt` ascending, then `Id` |

### GetCatalogCoursesQuery (MODIFIED)

Adds `string? Search = null` and `CatalogSort Sort = CatalogSort.NextSession`. The validator adds the
search rule (at most 200 characters after trimming) and `Sort` must be a defined value.

### ICatalogReadRepository.GetPageAsync (MODIFIED signature)

`GetPageAsync(DateTimeOffset now, CatalogListFilter filter, int pageNumber, int pageSize, CancellationToken)`.
The private `PublishedCourseRow` gains `CreatedAt` so it can be sorted on. `CatalogCourseRow` (the
returned row) is unchanged.

## Matching rule (shared)

`TextSearch.Pattern` (Infrastructure) turns the trimmed search text into the pattern `%<escaped text>%`
with `LikePatterns.Escape`. A value matches when `ILIKE(unaccent(value), unaccent(pattern), escape '\')`
is true. EF Core can't turn a C# helper method into SQL, so each repository writes that test inline in its
query, as `EF.Functions.ILike(EF.Functions.Unaccent(value), EF.Functions.Unaccent(pattern),
LikePatterns.EscapeCharacter)`:

- **Courses**:
  `matches(Title) OR EXISTS (user WHERE user.Id = course.TeacherId AND matches(user.DisplayName))`
- **Catalog**: `matches(Title) OR matches(TeacherDisplayName)` on the already joined row

The search is applied after the role's visibility rules (and, for the Catalog, after the Published-only
rule) and before counting and paging.

## Frontend state (address)

| Page | Parameter | Values | Default (not written) |
|------|-----------|--------|-----------------------|
| `/courses` | `search` | text, ≤ 200 | empty |
| `/courses` | `sort` | `newest`, `oldest` | `newest` |
| `/courses` | `status`, `teacherId` | unchanged (016, Admins only) | none |
| `/courses` | `page` | ≥ 1 | 1 |
| `/catalog` | `search` | text, ≤ 200 | empty |
| `/catalog` | `sort` | `next`, `newest`, `oldest` | `next` |
| `/catalog` | `page` | ≥ 1 | 1 |

Unknown values read from the address are dropped and the default is used. A `search` longer than 200
characters is cut to its first 200. On `/courses`, `status` and `teacherId` are applied only for Admins. Changing `search` or `sort`
removes `page`.
