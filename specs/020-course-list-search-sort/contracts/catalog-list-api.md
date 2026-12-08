# Contract: Catalog search and sort (020 US3)

## GET /api/catalog/courses (existing, extended)

Anonymous, rate-limited by `CatalogPerIp` (60 a minute per IP), unchanged. Published courses only.

### Query parameters

| Name | Type | Default | Rules |
|------|------|---------|-------|
| `page` | int | 1 | unchanged |
| `pageSize` | int | 20 | unchanged |
| `search` | string | none | NEW. Same rules as on `/api/courses`: title or teacher display name, "contains", ignoring letter case and accents; at most 200 characters; `%`, `_` and `\` literal |
| `sort` | string | `next` | NEW. `next` (soonest upcoming session first, undated last, then title, then ID: today's order), `newest` or `oldest` (creation date, then ID). Case ignored. |

`totalCount` counts the matching Published courses.

Examples:

```text
GET /api/catalog/courses?search=popescu
GET /api/catalog/courses?sort=newest&page=2
```

### 200 OK

Unchanged from 006 and 019 (`items[]` with `teacherDisplayName`, `nextSessionStartsAt`,
`upcomingSessionCount`, `coverUrl`; paging fields).

### Errors

| Status | When |
|--------|------|
| 400 | `search` over 200 characters or unknown `sort` (validation problem) |
| 429 | Over the `CatalogPerIp` limit (unchanged) |
