# Contract: Course list search and sort (020 US1, US2)

## GET /api/courses (existing, extended)

Policy `AuthenticatedUser`, unchanged. The parameters narrow what the caller can already see: Admins
every course, Teachers their own, Students Published courses plus those they are actively enrolled in.

### Query parameters

| Name | Type | Default | Rules |
|------|------|---------|-------|
| `pageNumber` | int | 1 | unchanged |
| `pageSize` | int | 10 | unchanged (1–100) |
| `search` | string | none | CHANGED. Trimmed; empty means none; at most 200 characters. A course matches when its **title or its teacher's display name** contains the text, ignoring letter case and accents. `%`, `_` and `\` are literal. |
| `status` | string | none | unchanged (016) |
| `teacherId` | GUID | none | unchanged (016) |
| `sort` | string | `newest` | NEW. `newest` or `oldest` (case ignored): creation date, then course ID |

All given parameters combine (AND). Paging applies after filtering; `totalCount` counts the matching set.

Examples:

```text
GET /api/courses?search=stefan
GET /api/courses?search=algebra&sort=oldest&pageNumber=2
```

### 200 OK

Unchanged from 016 and 019 (`items[]` with `teacherDisplayName`, `coverUrl`; paging fields).

### Errors

| Status | When |
|--------|------|
| 400 | `search` over 200 characters, unknown `sort`, unknown `status`, empty-GUID `teacherId` (validation problem) |
| 401 | Not signed in |
