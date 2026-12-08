# Research: Course Cover Image (019)

## R1. Upload pipeline

**Decision**: Reuse 014's avatar pattern.

1. `PUT /api/courses/{id}/cover` (multipart: `file`, `cropX`, `cropY`, `cropWidth`, `cropHeight`). The
   handler checks access and the file:
   - the type by magic bytes (`AvatarImageType.Sniff`'s rules, moved or shared as a common image sniffer);
   - the size (at most 5 MB, not empty);
   - the crop area (`CoverCropArea`).
   It then stores the original under `courses/{courseId}/covers/{uploadId}/original`, calls
   `course.StartCoverUpload(uploadId, crop, now)`, saves, and enqueues `ProcessCourseCoverJob`. Answer:
   202 with `coverUploadStatus: "Scanning"`.
2. `ProcessCourseCoverJobHandler`:
   - Skips and deletes the original when the upload is no longer the pending one.
   - Scans with `IMalwareScanner`. When ClamAV is unreachable it throws, so Hangfire retries (fail-closed).
   - Decodes, orients and crops with the stored crop area, then writes two WebP files:
     `courses/{courseId}/covers/{uploadId}/card.webp` (640 × 360) and `…/banner.webp` (1280 × 720).
   - Calls `course.CompleteCoverUpload(uploadId, now)` and saves, then deletes the original and the
     previous cover's folder.
   - Infected, unreadable, out-of-bounds or format-mismatch files: `RejectCoverUpload`, and the original
     is deleted.
3. `RescanPendingCourseCoversJob` (recurring, as `RescanPendingAvatarsJob`) re-enqueues uploads Scanning
   for more than 10 minutes.

**Rationale**: The pattern is proven in 014: the old picture stays until the new one passes (FR-006),
nothing unscanned is ever served (FR-004), and the job is idempotent.

**Alternatives**: Scanning in the request (blocks up to the ClamAV timeout, and the request fails when
ClamAV is down); cropping in the browser and uploading only the cropped picture (the browser's canvas
output would still need scanning and re-encoding, and loses quality on a second re-encode; a tampered
client could skip the crop anyway).

## R2. Framing (clarification 1, FR-005)

**Decision**: The frontend uses `react-easy-crop` with `aspect={16 / 9}`:

- A zoom slider (`<input type="range">`), so zoom works with the keyboard as well as the wheel and pinch.
- Arrow keys move the frame. Check the library's keyboard support when installing; if it is missing,
  add a small `onKeyDown` handler on the crop area that moves it by 10 pixels.
- The frame starts centred and as large as fits.

It reports `croppedAreaPixels` in the picture's oriented pixel space, and those values are sent as
`cropX/Y/Width/Height`. The minimum zoom is clamped so the crop area never falls below 640 × 360 source
pixels. The browser checks `naturalWidth/naturalHeight` first and refuses pictures below 640 × 360 without
uploading.

**Rationale**: It handles mouse, touch, wheel and pinch, and is small and widely used. The server still
validates the rectangle.

**Alternatives**: A hand-written cropper (much more code and testing); `react-image-crop` (free-form
crops, with no built-in zoom).

## R3. Crop validation

**Decision**: `CoverCropArea(X, Y, Width, Height)` (a Domain record in `Domain/Entities`, since Domain has no
value-object folder) requires X, Y ≥ 0,
Width ≥ 640, Height ≥ 360, and Width / Height within 1% of 16:9; rounding in the browser can be off by a
pixel. The job also checks that the area fits inside the oriented picture. If it doesn't, the upload is
rejected and the user sees "This file was rejected". The decoded picture may be at most 8000 × 8000
pixels, a decode-bomb guard as in 014 (where it is 4096).

**Rationale**: The checks can't be trusted to the client, and the picture's size is known only after
decoding, in the job.

**Small pictures**: the size message ("at least 640 × 360") comes from the browser, which reads
`naturalWidth/naturalHeight` before uploading. The server does not decode in the request, so a modified
client that sends a smaller picture with a valid crop gets the generic "This file was rejected" after
the job's bounds check. This is accepted: no normal user can reach it, and nothing unsafe is shown.
Reading the header size in the upload handler was rejected because it needs a new header-reader
interface for a case only a tampered client hits.

## R4. Image processing

**Decision**: `SkiaCourseCoverImageProcessor` (Infrastructure, SkiaSharp) mirrors
`SkiaAvatarImageProcessor`:

- It reads the header and refuses pictures over the pixel limit before decoding.
- It applies the EXIF orientation, crops the area, and resizes with high-quality sampling to 1280 × 720
  and 640 × 360.
- It encodes WebP at quality 82. Re-encoding drops all metadata, EXIF location included, and keeps only
  the first frame of an animated picture.

**Rationale**: It reuses the library and approach already reviewed in 014, so no new NuGet package is
needed.

## R5. Serving covers (clarification 2, FR-011, FR-012)

**Decision**:

- **Published** courses: `coverUrl` is the relative path `/api/public/course-covers/{courseId}/{coverId}/card`
  (or `/banner`), where `coverId` is the accepted upload's ID.
  - `GetPublicCourseCoverEndpoint` is anonymous. Its query checks that the course exists, is Published,
    and that its current `CoverId == coverId`. It then streams the WebP from storage with
    `Cache-Control: public, max-age=86400, immutable` and an `ETag` of `coverId-size`.
  - Anything else answers 404 with `Cache-Control: no-store`.
  - Rate limit `CourseCoverPerIp`: 600 requests a minute per IP, separate from the catalog's 60, so a page
    of covers doesn't use up the catalog's budget.
- **Draft and Archived** courses: `coverUrl` is a 1-hour signed storage URL (`IFileStorage.GetStreamUrl`,
  `image/webp`), only in responses to users who may see the course.
- The frontend turns relative paths into absolute ones with `apiBaseUrl` (`lib/api-client.ts`).

**Rationale**:

- A new cover gets a new `coverId`, so lists never show a stale picture (FR-012).
- A replaced or unpublished cover stops being served by the API at once, and caches expire within 24
  hours (FR-011).
- No bucket policy change is needed, so there is no Platform work.

**Alternatives**: Public-read bucket prefix (different setup per provider, and an unpublished cover stays
public); signed URLs with an expiry rounded to the day (stable for caching, but the first load after
midnight changes every URL, and the expiry is tied to the storage key clock).

## R6. Responses that carry covers

**Decision**:

- `CatalogCourseItemResponse` and `CatalogCourseDetailsResponse` gain `coverUrl` and `coverBannerUrl`
  (null when there is no cover).
- `CourseListItemResponse` gains `coverUrl`.
- `GetCourseByIdResponse` gains `coverUrl`, `coverBannerUrl`, and, for the owner and Admins only,
  `coverUploadStatus` (`Scanning`, `Rejected` or null).
- One helper, `CourseCoverUrls.For(courseId, coverId, status, size)`, picks the public path or a signed
  URL.

**Rationale**: Every list and details screen gets what it needs from the responses it already loads; no
extra requests.

## R7. Concurrency

**Decision**: Map `xmin` as `Course`'s row version (`IsRowVersion()`), as `CourseSession` does. The
cover job catches `ConcurrencyConflictException`, re-reads the course, and keeps or deletes its files
depending on whether it became the current cover, as the avatar job does.

**Consequence**: Other course writes can now conflict too, though only in the short window while a cover
job saves. `ArchiveCourse` already catches `ConcurrencyConflictException`. The Api has no global mapping
for it, so an uncaught conflict would be a 500. Each other command that saves a `Course` (update details,
publish, unpublish, reassign, restore, delete, upload and remove cover) catches it and retries once after
re-reading the course. Task: list and cover these handlers.

## R8. Archived courses

**Decision**: The cover methods do not call `EnsureNotArchived`. The spec (FR-002) lets the owner and
Admins change covers in every status. The cover is presentation, not course content, and an Admin may
need to remove an unsuitable picture from an archived course. `Course.Restore` stays the only change to
course content on an archived course.

## R9. Deletion and cleanup

**Decision**:

- Replace or remove: delete the previous cover's folder (`courses/{id}/covers/{oldCoverId}/`) with
  `DeleteByPrefixAsync`, through a `DeleteStoredFolderJob`. If the existing `DeleteStoredFileJob` can't
  take a prefix, a small sibling job is added.
- Deleting a Draft course enqueues the delete of `courses/{id}/covers/` after the save.
- A rejected upload: the original is deleted.

## R10. Tests

**Decision**:

- **Domain**: `CoverCropArea` bounds and ratio; the `Course` cover methods (start replaces pending,
  complete only for the pending upload, reject, remove, every status).
- **Application**: the upload and remove handlers (each error, owner/Admin/other teacher/student); the
  validator; the job handler with a fake scanner and processor (clean, infected, ClamAV down → throws,
  stale upload, concurrency); the public-cover query (Published plus current → file; otherwise not found).
- **Infrastructure**: the Skia processor on small generated pictures (crop size, orientation, metadata
  removed, out-of-bounds refused).
- **Api**: the upload endpoint (202, 400 errors, 413), remove (204, 403, 404), and the public endpoint
  (200 with cache headers, 404 no-store).
- **Frontend**: `CourseCover` (picture, placeholder, load error falls back); the placeholder colour is
  stable; `CoverEditor` (refuses small or wrong files, sends the crop, shows Scanning and Rejected); the
  cards render the cover.
