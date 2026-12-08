# Contract: Teacher's students (018 US4)

## GET /api/me/students

Everyone who is or was enrolled in a course the caller teaches, one item per student. Policy
`TeacherOrAdmin`; the handler also requires the Teacher role.

### Query parameters

| Name | Type | Default | Rules |
|------|------|---------|-------|
| `search` | string | none | Trimmed; at most 100 characters. Case-insensitive partial match on display name; also on email when the caller is an Admin |
| `courseId` | guid | none | Only students with an enrollment in this course. A course the caller doesn't teach matches nobody (empty list, not an error) |
| `status` | `all` \| `enrolled` \| `left` | `all` | `enrolled`: Active in at least one of the caller's courses; `left`: Active in none. Case ignored |
| `page` | int | 1 | ≥ 1 |
| `pageSize` | int | 20 | 1–50 |

### 200 OK

```json
{
  "items": [
    {
      "studentId": "5d9e…",
      "displayName": "Ion Rusu",
      "email": null,
      "avatarUrl": "https://…",
      "isActive": true,
      "firstEnrolledAt": "2026-10-01T08:00:00+00:00",
      "courses": [
        {
          "courseId": "1b2a…",
          "courseTitle": "Algebra I",
          "courseStatus": "Published",
          "enrollmentStatus": "Active",
          "enrolledAt": "2026-10-01T08:00:00+00:00",
          "withdrawnAt": null,
          "wasRemoved": false
        },
        {
          "courseId": "7c11…",
          "courseTitle": "Geometry",
          "courseStatus": "Archived",
          "enrollmentStatus": "Withdrawn",
          "enrolledAt": "2026-09-01T08:00:00+00:00",
          "withdrawnAt": "2026-11-02T10:00:00+00:00",
          "wasRemoved": true
        }
      ]
    }
  ],
  "courses": [
    { "courseId": "1b2a…", "title": "Algebra I", "status": "Published" },
    { "courseId": "7c11…", "title": "Geometry", "status": "Archived" }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

- **Sorting**: `items` are sorted by `displayName`, then `studentId`. Each item lists only the caller's
  courses, ordered by course title.
- **`courses`**: the filter options, meaning every course the caller teaches that has at least one
  enrollment, ordered by title. It is not affected by the filters.
- **What the UI shows**: `enrollmentStatus` Active is "Enrolled" and Withdrawn is "Left". `wasRemoved` may
  add "removed by you" as a hint. `avatarUrl` is `null` when there is no avatar.
  `email` is always `null` for teachers (014 FR-005); only an Admin who also teaches gets it.
- **Read only (FR-021)**: no write operations are added.

### Errors

| Status | When |
|--------|------|
| 400 | `status`, `page`, `pageSize` or `search` invalid (validation problem) |
| 401 | Not signed in |
| 403 | Signed in without the Teacher role |
