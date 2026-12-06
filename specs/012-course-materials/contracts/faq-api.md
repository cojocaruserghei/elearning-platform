# Contract: Course FAQ API

**Feature**: [../spec.md](../spec.md) | **Data model**: [../data-model.md](../data-model.md) |
**Research**: [../research.md](../research.md) (R8, R11)

Backend owns this contract. DTOs live in `src/EducationPlatform.Api/Endpoints/Faq/DTO/`; the
frontend mirrors them in `features/faq/types.ts`.

Access and error format are the same as in [materials-api.md](./materials-api.md): non-readers get 404,
students changing anything get 403, changes on an Archived course get 409 `CourseArchived`.

| Error code | Status | When |
|------------|--------|------|
| `NotFound` | 404 | Course or entry missing (or in another course), or the caller can't read the course |
| `Forbidden` | 403 | A student tries to change the FAQ |
| `CourseArchived` | 409 | Any change on an Archived course |
| `FaqLimitReached` | 409 | Adding a 101st entry (FR-010) |
| `OrderMismatch` | 400 | The reorder list isn't exactly the course's entry IDs |
| Validation | 400 | `question` or `answer` breaks the `CourseFaqItem` rules in data-model.md |

## `GET /api/courses/{courseId}/faq`

Readers. **200 OK**:

```json
{
  "items": [
    { "id": "1d2e…", "question": "Where are the slides?", "answer": "Under **Materials**.", "sortOrder": 0, "updatedAt": "2026-12-06T09:00:00Z" }
  ]
}
```

Ordered by `sortOrder`, then creation time. Empty course → `items: []`.

## `POST /api/courses/{courseId}/faq`

Owner or Admin. Body:

```json
{ "question": "Where are the slides?", "answer": "Under **Materials**." }
```

**201 Created**, `Location: /api/courses/{courseId}/faq/{id}`, body: the new `FaqItem`. It goes at the
end (`max sortOrder + 1`). Notifies Active-enrollment students with `FaqUpdated`.

## `PUT /api/courses/{courseId}/faq/{itemId}`

Owner or Admin. Same body as POST. **204 No Content**. Notifies students with `FaqUpdated`. Last write
wins.

## `PUT /api/courses/{courseId}/faq/order`

Owner or Admin. Body: every entry ID of the course, in the new order.

```json
{ "itemIds": ["1d2e…", "7a9b…", "c3f0…"] }
```

**204 No Content**. `sortOrder` becomes 0, 1, 2… Missing, extra or repeated IDs → 400 `OrderMismatch`.
No notification.

Route note: `order` is a literal segment; FastEndpoints matches it before `{itemId}` because the
`{itemId}` route is constrained to `guid`.

## `DELETE /api/courses/{courseId}/faq/{itemId}`

Owner or Admin. **204 No Content**. Remaining entries keep their relative order (gaps are allowed). No
notification.
