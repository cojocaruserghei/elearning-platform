# Data Model: Course Cover Image (019)

## Course (EXTENSION, 001)

New fields (all optional; existing rows get nulls, so no backfill is needed):

| Field | Type | Rule |
|-------|------|------|
| `CoverId` | Guid? | The accepted upload's ID. Its pictures are under `courses/{Id}/covers/{CoverId}/`. Null = no cover (placeholder) |
| `PendingCoverUploadId` | Guid? | The upload being scanned. At most one; a new upload replaces it |
| `PendingCoverCrop` | `CoverCropArea`? | The crop area of the pending upload, stored as four integer columns |
| `CoverUploadStatus` | `CourseCoverUploadStatus`? | `Scanning` while pending; `Rejected` after a failed check, until the next upload or remove; null otherwise |
| `xmin` | uint (row version) | Concurrency token (research R7) |

Methods (time passed in; allowed in every course status, research R8):

- `StartCoverUpload(uploadId, crop, now)`: sets the pending upload and crop, status `Scanning`, and
  returns the upload it replaced (its original is deleted). Throws `ArgumentException` for an empty
  `uploadId`.
- `CompleteCoverUpload(uploadId, now)`: only when `uploadId == PendingCoverUploadId`. Sets
  `CoverId = uploadId`, clears the pending fields and the status, and returns the previous `CoverId`.
  Otherwise it returns a "not pending" result and changes nothing.
- `RejectCoverUpload(uploadId, now)`: only for the pending upload. Clears the pending fields and sets the
  status to `Rejected`. `CoverId` is unchanged. `Rejected` stays until `StartCoverUpload` (sets `Scanning`)
  or `RemoveCover` (clears it), so the owner learns about it even if they left the page during the scan.
- `RemoveCover(now)`: clears `CoverId`, the pending fields and the status, and returns the removed
  `CoverId`.

Each method sets `UpdatedAt`.

## CoverCropArea (NEW record, Domain)

| Field | Type | Rule |
|-------|------|------|
| `X`, `Y` | int | ≥ 0, in pixels of the oriented picture |
| `Width` | int | ≥ 640 |
| `Height` | int | ≥ 360 |
| ratio | — | `Width / Height` within 1% of 16 / 9 |

That the area fits inside the picture is checked in the job, after decoding (research R3).

## CourseCoverUploadStatus (NEW enum)

`Scanning = 1`, `Rejected = 2`, stored as an int with a check constraint.

## Upload state transitions (BR-001)

```text
(none) --upload--> Scanning --clean + fits--> (none) and CoverId = upload
                     |  \--infected / unreadable / out of bounds--> Rejected
                     \--newer upload--> Scanning (newer)        Rejected --upload--> Scanning
any --remove--> (none), CoverId = null
```

## Stored files (object storage, 012)

| Key | Content |
|-----|---------|
| `courses/{courseId}/covers/{uploadId}/original` | The upload, until the job finishes |
| `courses/{courseId}/covers/{coverId}/card.webp` | 640 × 360 WebP |
| `courses/{courseId}/covers/{coverId}/banner.webp` | 1280 × 720 WebP |

Keys are built only by `StorageKeys`, never from file names.

## CourseCoverRules and CourseCoverOptions (Application)

| Name | Value |
|------|-------|
| `MaxBytes` | 5 MB |
| `MinWidth` × `MinHeight` | 640 × 360 |
| `MaxPixels` | 8000 (width or height) |
| `CardSize` / `BannerSize` | 640 × 360 / 1280 × 720 |
| `ContentType` | `image/webp` |
| `Options.SignedLinkMinutes` | 60 (Draft and Archived covers) |
| `Options.PublicCacheSeconds` | 86 400 (FR-011) |
| `Options.PendingRescanAfterMinutes` | 10 |

## Migration

`AddCourseCover`:

- Adds the `Courses` columns `CoverId`, `PendingCoverUploadId`, `PendingCoverCropX/Y/Width/Height` and
  `CoverUploadStatus` (with a check constraint).
- Adds an index on `PendingCoverUploadId` where it is not null, for the rescan sweep.
- `xmin` is a system column, so mapping it adds no column.
