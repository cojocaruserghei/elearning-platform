# Contract: Course list with search and filters (016 US1)

## GET /api/courses (existing, extended)

Policy `AuthenticatedUser`, unchanged. The new parameters narrow the set the caller can already see:
Admins every course, Teachers their own, Students Published courses plus those they are actively enrolled
in. Only the Admin UI offers them.

### Query parameters

| Name | Type | Default | Rules |
|------|------|---------|-------|
| `pageNumber` | int | 1 | unchanged |
| `pageSize` | int | 10 | unchanged |
| `search` | string | none | NEW. Trimmed; empty means none; at most 200 characters; case-insensitive match on any part of the title; `%`, `_` and `\` are matched literally |
| `status` | string | none | NEW. `Draft`, `Published` or `Archived`, case ignored |
| `teacherId` | GUID | none | NEW. Not `00000000-0000-0000-0000-000000000000` |

All given parameters combine (AND). Paging applies after filtering; `totalCount` counts the filtered set.

> Since 020, `search` also matches the teacher's display name and ignores accents, and a `sort` parameter
> was added (see specs/020-course-list-search-sort/contracts/courses-list-api.md).

### 200 OK

Unchanged shape, with one new field per item:

```json
{
  "items": [
    {
      "id": "1b2a…",
      "title": "Algebra I",
      "description": "…",
      "teacherId": "5d9e…",
      "teacherDisplayName": "Ana Popescu",
      "status": "Draft",
      "createdAt": "2026-11-02T10:00:00+00:00",
      "updatedAt": "2026-11-03T10:00:00+00:00"
    }
  ],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1
}
```

`teacherDisplayName` is `string | null`; adding it doesn't break existing callers.

### Errors

| Status | When |
|--------|------|
| 400 | `search` over 200 characters, unknown `status`, empty-GUID `teacherId` (validation problem) |
| 401 | Not signed in |
