# Contract: Admin Dashboard API

**Feature**: [../spec.md](../spec.md) | **Data model**: [../data-model.md](../data-model.md)

Owner: Backend (`src/EducationPlatform.Api/Endpoints/AdminDashboard/DTO/`). Frontend mirrors it in
`src/features/admin-dashboard/types.ts` and `api/admin-dashboard-api.ts`.

All three endpoints:

- `GET`, policy `AdminOnly`, bearer token as for every API call.
- 401 without a valid token; 403 for Teachers, Students and anyone else without the Admin role.
- Read only: no writes, no notifications, no emails.
- `generatedAt` is the server time (UTC, ISO 8601) when the figures were computed.
- JSON property names are camelCase, as in the rest of the API.

## GET /api/admin/dashboard/summary

Headline figures (US1).

**200 OK**

```json
{
  "courses": { "draft": 3, "published": 5, "archived": 2, "total": 10 },
  "students": { "enrolled": 6, "notEnrolled": 4, "total": 10 },
  "recordings": { "count": 4, "totalSeconds": 7200 },
  "documents": { "count": 7, "totalBytes": 14680064 },
  "generatedAt": "2026-12-11T09:30:00Z"
}
```

| Error | Status |
|-------|--------|
| `Forbidden` | 403 |

## GET /api/admin/dashboard/course-enrollments

Size groups and top 5 (US2).

**200 OK**

```json
{
  "sizeGroups": [
    { "key": "none", "minStudents": 0, "maxStudents": 0, "courseCount": 1 },
    { "key": "small", "minStudents": 1, "maxStudents": 10, "courseCount": 5 },
    { "key": "medium", "minStudents": 11, "maxStudents": 50, "courseCount": 1 },
    { "key": "large", "minStudents": 51, "maxStudents": null, "courseCount": 1 }
  ],
  "topCourses": [
    {
      "rank": 1,
      "courseId": "0b9c6f1e-3d2a-4c55-9a8e-2f0d1a7b6c11",
      "title": "Algebra 101",
      "status": "Published",
      "teacherDisplayName": "Ana Popescu",
      "enrolledStudents": 60
    }
  ],
  "generatedAt": "2026-12-11T09:30:00Z"
}
```

- `sizeGroups` always has the four entries in this order; `maxStudents` is null for the last.
- `topCourses` has 0 to 5 entries, ordered by `rank`; `status` is `"Published"` or `"Archived"`.

| Error | Status |
|-------|--------|
| `Forbidden` | 403 |

## GET /api/admin/dashboard/trend

Enrollments and student registrations per period (US3).

**Query parameters**

| Name | Required | Values |
|------|----------|--------|
| `range` | no (default `Last30Days`) | `Last30Days`, `Last12Weeks`, `Last12Months` |
| `timeZone` | yes | IANA time zone ID, for example `Europe/Chisinau` |

**200 OK**

```json
{
  "range": "Last30Days",
  "timeZone": "Europe/Chisinau",
  "periods": [
    { "periodStart": "2026-11-12", "enrollments": 0, "registrations": 0 },
    { "periodStart": "2026-12-01", "enrollments": 1, "registrations": 2 },
    { "periodStart": "2026-12-11", "enrollments": 5, "registrations": 3 }
  ],
  "totals": { "enrollments": 6, "registrations": 5 },
  "generatedAt": "2026-12-11T09:30:00Z"
}
```

- `periods` has exactly 30, 12 or 12 entries, oldest first, the last one being the current period; empty periods
  have zeros. (The example shows three entries for brevity.)
- `periodStart` is a local date (`yyyy-MM-dd`) in `timeZone`; for weeks it is a Monday, for months the 1st.

| Error | Status |
|-------|--------|
| Validation (unknown `range`, missing or unknown `timeZone`) | 400 `ValidationProblemDetails` |
| `Forbidden` | 403 |

## Frontend query keys

```text
adminDashboardQueryKeys.all                    = ['admin-dashboard']
adminDashboardQueryKeys.summary()              = ['admin-dashboard', 'summary']
adminDashboardQueryKeys.courseEnrollments()    = ['admin-dashboard', 'course-enrollments']
adminDashboardQueryKeys.trend(range, timeZone) = ['admin-dashboard', 'trend', range, timeZone]
```

"Refresh" invalidates `adminDashboardQueryKeys.all`.
