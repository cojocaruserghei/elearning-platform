# Contract: Course Materials API

**Feature**: [../spec.md](../spec.md) | **Data model**: [../data-model.md](../data-model.md) |
**Research**: [../research.md](../research.md)

Backend owns this contract (AGENTS.md). DTOs live in
`src/EducationPlatform.Api/Endpoints/Materials/DTO/`; the frontend mirrors them in
`features/materials/types.ts`.

All endpoints need an authenticated user (`AuthenticatedUser` policy). Course roles are checked in the
handler through `CourseContentAccess` (research R8): callers who can't read the course get **404**, never
403, so the course's existence isn't revealed. Errors are `ProblemDetails` with an `error` code in
`extensions`.

| Error code | Status | When |
|------------|--------|------|
| `NotFound` | 404 | Course or material missing, or the caller can't read the course |
| `Forbidden` | 403 | A student (who can read) tries to change something |
| `CourseArchived` | 409 | Any change on an Archived course |
| `QuotaExceeded` | 409 | The file doesn't fit in the course quota |
| `NotAvailable` | 409 | Staff download a `Pending` or `Infected` material |
| `TooLarge`, `EmptyFile`, `ExtensionNotAllowed`, `ContentMismatch` | 400 | File checks (research R4) |
| — | 413 | Body over 25 MB + 64 KB, cut off by Kestrel before it's read |

## `POST /api/courses/{courseId}/materials`

Owner or Admin. `multipart/form-data`, one file per request.

| Part | Type | Rules |
|------|------|-------|
| `file` | file | Required. 1 byte to 25 MB. Extension and content must match (research R4) |
| `title` | text | Optional. `CourseMaterial.Title` |
| `description` | text | Optional. `CourseMaterial.Description` |

**201 Created**, `Location: /api/courses/{courseId}/materials/{id}`, body: one `MaterialResponse` with
`scanStatus: "Pending"`.

**409 `QuotaExceeded`** extensions:

```json
{ "error": "QuotaExceeded", "quotaBytes": 1073741824, "usedBytes": 1070000000, "remainingBytes": 3741824 }
```

Order of checks: access (404/403) → Archived (409) → field validation (400) → file type (400) →
quota pre-check (409) → store → reserve quota in a transaction (409) → 201.

## `GET /api/courses/{courseId}/materials`

Readers (Admin, the course's teacher, students with an Active enrollment).

**200 OK**:

```json
{
  "materials": [
    {
      "id": "8c1f…",
      "title": "Week 1 slides",
      "description": null,
      "fileName": "week1.pptx",
      "contentType": "application/vnd.openxmlformats-officedocument.presentationml.presentation",
      "sizeBytes": 2483112,
      "scanStatus": "Clean",
      "uploadedAt": "2026-12-06T09:15:00Z"
    }
  ],
  "usage": { "usedBytes": 2483112, "quotaBytes": 1073741824 }
}
```

- Newest first (`uploadedAt` descending).
- Students get only `Clean` materials and `usage: null`.
- Staff get every status (`Pending`, `Clean`, `Infected`) and `usage`.
- `scanStatus` is serialized as its name.
- `uploadedById` is not returned (privacy).

## `GET /api/courses/{courseId}/materials/{materialId}/download`

Readers.

**200 OK**:

```json
{ "url": "https://storage.example/course-files/courses/…?X-Amz-Signature=…", "expiresAt": "2026-12-06T09:20:00Z" }
```

- The URL is valid for 5 minutes and sets `Content-Disposition: attachment; filename*=UTF-8''…` with the
  safe file name, and the stored content type (research R9).
- Students: a material that isn't `Clean` → 404.
- Staff: `Pending` or `Infected` → 409 `NotAvailable`.
- The URL itself is never logged.

## `DELETE /api/courses/{courseId}/materials/{materialId}`

Owner or Admin. **204 No Content**.

- Removes the row and schedules `DeleteStoredFileJob` in the same unit of work (research R10).
- Allowed for any scan status. Sends no notification.
- Errors: 403, 404, 409 `CourseArchived`.

## Notifications produced (research R7)

| Trigger | Type | Recipients |
|---------|------|------------|
| Scan → `Clean` | `MaterialAdded` (combined per course for 5 minutes) | Active-enrollment students |
| Scan → `Infected` | `MaterialRejected` | The uploader |

Upload and delete themselves notify no one.
