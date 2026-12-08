# Contract: Course cover API (019)

## PUT /api/courses/{id}/cover

Upload a new cover. Policy `TeacherOrAdmin`; the handler requires the course's owner or an Admin.
`multipart/form-data`:

| Field | Type | Rule |
|-------|------|------|
| `file` | file | JPEG, PNG or WebP by content; 1 byte to 5 MB |
| `cropX`, `cropY` | int | ≥ 0 |
| `cropWidth`, `cropHeight` | int | ≥ 640 × 360, 16:9 within 1% |

**202 Accepted**

```json
{ "coverUploadStatus": "Scanning" }
```

| Status | When |
|--------|------|
| 400 | `EmptyFile`, `UnsupportedType`, `InvalidCrop` (validation problem naming the field) |
| 403 | Not the owner and not an Admin |
| 404 | No such course |
| 413 | Body over 5 MB + 64 KB ("A picture can be at most 5 MB.") |

A failed scan or an area outside the picture is not an HTTP error: the course's `coverUploadStatus`
becomes `Rejected`.

## DELETE /api/courses/{id}/cover

Policy `TeacherOrAdmin`; the owner or an Admin. **204**, also when there was no cover. 403 and 404 as
above. A pending upload is dropped too.

## GET /api/public/course-covers/{courseId}/{coverId}/{size}

Anonymous; rate limit `CourseCoverPerIp` (600 per minute per IP). `size` is `card` or `banner`.

- **200** `image/webp` when the course is Published and `coverId` is its current cover.
  Headers: `Cache-Control: public, max-age=86400, immutable`, `ETag: "{coverId}-{size}"`.
- **404** otherwise (unknown course, not Published, old cover, wrong size), with `Cache-Control: no-store`.
- **429** over the rate limit.

## Changes to existing responses

| Response | New fields |
|----------|------------|
| Catalog list item (`GET /api/catalog/courses`) | `coverUrl` |
| Catalog details (`GET /api/catalog/courses/{id}`) | `coverUrl`, `coverBannerUrl` |
| Course list item (`GET /api/courses`) | `coverUrl` |
| Course details (`GET /api/courses/{id}`) | `coverUrl`, `coverBannerUrl`, `coverUploadStatus` (owner and Admins only; otherwise null) |

The URL values (null when there is no cover):

- **Published**: a relative path, `/api/public/course-covers/{courseId}/{coverId}/card` or `/banner`. The
  client prefixes it with the API base URL.
- **Draft or Archived**: an absolute signed storage URL valid for 1 hour.

`coverUploadStatus` is `"Scanning"`, `"Rejected"` or null.
