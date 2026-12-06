# Research: Course Materials and FAQ

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-06

Each section records a decision, why it was made and what else was considered. The checklist items in
`checklists/` that a decision answers are named in brackets (for example `security CHK001`). The
checklist markers themselves belong to the reviewer and are not changed here.

## R1. `IFileStorage`: what 012 ships (FR-001)

**Decision**:
- `Application/Common/Interfaces/IFileStorage.cs`, shared by 012, 013 and 014:
  - `PutAsync(key, stream, contentType, cancellationToken)`
  - `OpenReadAsync(key, cancellationToken)`: a read stream, used by the virus scan (R6).
  - `DeleteAsync(key, cancellationToken)`: succeeds when the object is already gone.
  - `GetReadUrl(key, downloadFileName, lifetime)`: returns `SignedUrl(Uri Url, DateTimeOffset ExpiresAt)`.
- Keys are built by the server only: `courses/{courseId}/materials/{materialId}` (FR-002). A helper,
  `StorageKeys.CourseMaterial(courseId, materialId)`, is the one place that formats them.
- **The HLS playlist method that FR-001 lists is not added in 012.** Signing an HLS playlist means
  rewriting every segment URL or using provider-specific cookies or policies. That design belongs to
  013, which owns playlists. 013 adds the method to the same interface when it plans recordings. The
  spec's FR-001 gets a note saying so (task in Polish).

**Rationale**: The four operations are all 012 needs, and each maps directly to S3 and Azure Blob calls.
An HLS method designed now, without 013's segment layout, would probably be wrong.

**Alternatives considered**:
- A full HLS signing method now: no consumer to test it against.
- `IFormFile` or ASP.NET types in the interface: breaks Principle I, so `Stream` is used.

## R2. Providers and configuration (FR-001, SC-003)

**Decision**:
- **S3** (`Infrastructure/Storage/S3FileStorage.cs`) with `AWSSDK.S3`. It serves both MinIO
  (`ServiceUrl` set, `ForcePathStyle = true`) and AWS S3 (`Region` set, no `ServiceUrl`).
- **Azure Blob** (`Infrastructure/Storage/AzureBlobFileStorage.cs`) with `Azure.Storage.Blobs`. Read
  URLs are SAS URLs with read permission only.
- **Choice by configuration** in `Storage:Provider` (`S3` or `AzureBlob`), validated at startup with
  `ValidateOnStart`, as 009 does for SMTP:

  | Key | Meaning |
  |-----|---------|
  | `Storage:Provider` | `S3` or `AzureBlob` |
  | `Storage:CourseQuotaBytes` | default `1073741824` (FR-004) |
  | `Storage:S3:{ServiceUrl, Region, Bucket, AccessKey, SecretKey, ForcePathStyle}` | |
  | `Storage:S3:PublicServiceUrl` | optional host used in signed URLs when the browser reaches storage by another address than the API does |
  | `Storage:AzureBlob:{ConnectionString, Container}` | |
  | `Storage:CreateBucketOnStartup` | `true` in Development only |

- Secrets (`SecretKey`, `ConnectionString`) come from user secrets or environment variables and are
  never committed (Principle V).
- **Bucket rules** [security CHK007]: private bucket or container, no public listing, no anonymous
  read. The API's credentials need only get, put and delete on that bucket. `docs/` says so for each
  provider.

**Rationale**: The S3 API covers MinIO and AWS S3 with one class, so switching between them is
configuration only (SC-003). Azure needs its own SDK, but it sits behind the same interface.

**Alternatives considered**:
- `Minio` .NET SDK: MinIO only; AWS S3 would still need the AWS SDK.
- A generic library (FluentStorage): one more abstraction over the two SDKs that the plan already
  needs, with less control over signed-URL headers.

## R3. Upload path and the 25 MB limit (FR-003, Assumptions)

**Decision**:
- **Through the API**, as the spec assumes. `POST /api/courses/{id}/materials` takes
  `multipart/form-data` with one `file` part and optional `title` and `description` fields.
- **Limits before reading the body** [security CHK002]:
  - The endpoint sets Kestrel's `MaxRequestBodySize` to 25 MB plus 64 KB for the form overhead. A
    larger body is cut off with 413 before it is read in full.
  - The form options limit the file part to 25 MB (`MultipartBodyLengthLimit`) and allow one file.
- **Buffering**: ASP.NET buffers the file to a temporary file on disk (above 64 KB), not to memory. The
  endpoint passes `IFormFile.OpenReadStream()` and the file name to the command; the Application layer
  never sees `IFormFile`.
- One file per request. The frontend sends several files as several requests, two at a time (R13).

**Rationale**: Direct-to-storage uploads (presigned PUT) would skip the API's type check and need a
second "confirm" call plus storage-side size limits for each provider. 25 MB through the API is small
enough to buffer on disk.

**Alternatives considered**:
- Presigned PUT from the browser: kept for later if files grow (013's recordings won't come from
  browsers either).
- Streaming multipart sections without buffering: the type check needs the first bytes and the ZIP
  directory at the end of Office files (R4), so the file must be seekable.

## R4. Type check: extension and content (FR-003)

**Decision**:
- **Allowed extensions**, case-insensitive: `pdf`, `doc`, `docx`, `xls`, `xlsx`, `ppt`, `pptx`, `png`,
  `jpg`, `jpeg`, `gif`, `webp`. Only the last extension counts, so `report.pdf.exe` is `.exe` and is
  rejected.
- **Content detection by magic bytes** [security CHK001], in a pure Application class
  (`Courses/Materials/FileTypeDetector.cs`, BCL only):

  | Kind | Signature | Extensions |
  |------|-----------|------------|
  | PDF | `%PDF-` | pdf |
  | PNG | `89 50 4E 47 0D 0A 1A 0A` | png |
  | JPEG | `FF D8 FF` | jpg, jpeg |
  | GIF | `GIF87a` or `GIF89a` | gif |
  | WebP | `RIFF` + 4 bytes + `WEBP` | webp |
  | OLE2 (legacy Office) | `D0 CF 11 E0 A1 B1 1A E1` | doc, xls, ppt |
  | OOXML | ZIP (`PK 03 04`) whose `[Content_Types].xml` exists and whose main part is `word/`, `xl/` or `ppt/` to match the extension | docx, xlsx, pptx |

- **Macros**: `docm`, `xlsm` and `pptm` aren't on the list. An OOXML file that contains
  `vbaProject.bin` is rejected even with a `.docx` name. Legacy OLE2 files can carry macros and aren't
  inspected further; ClamAV's Office macro signatures cover known threats (R6).
- **SVG** is not allowed (script risk). Animated GIFs are allowed [security CHK004].
- **Stored content type**: the canonical MIME type for the extension (for example
  `application/vnd.openxmlformats-officedocument.wordprocessingml.document`), never the browser's
  `Content-Type` header.
- **Errors** are 400 with `ProblemDetails` and one reason: `TooLarge`, `EmptyFile`,
  `ExtensionNotAllowed` or `ContentMismatch`.

**Rationale**: Magic bytes plus a check of the ZIP structure catch renamed executables and archives.
The detector is pure code, so it's unit-tested with small sample byte arrays (testing CHK004).

**Alternatives considered**:
- `MimeDetective` or libmagic bindings: a dependency for twelve formats.
- Trusting the browser's `Content-Type`: the client controls it.

## R5. Quota, the race for the last space, and upload order (FR-004, Edge Cases)

**Decision**:
- **Usage** = the sum of `SizeBytes` of the course's `Pending` and `Clean` materials (FR-004).
  Recordings (013) and `Infected` rows don't count.
- **Order in the upload command**:
  1. Check access, the Archived state and the file type (R4).
  2. A quick quota pre-check, which doesn't lock. If the file clearly doesn't fit, return 409 before
     storing anything.
  3. `IFileStorage.PutAsync` under a new key.
  4. **One transaction**: lock the course for materials, sum the usage again, and insert the `Pending`
     row only if it still fits. The scan job is scheduled in the same unit of work (015).
  5. If step 4 refuses (quota) or fails, delete the stored object and return 409 (or rethrow).
- **The lock**: `ICourseMaterialRepository.ReserveQuotaAsync(courseId, sizeBytes, quotaBytes)` runs
  inside a transaction opened by a new `IUnitOfWork.ExecuteInTransactionAsync(...)`. It takes
  `pg_advisory_xact_lock` keyed on the course ID. Two uploads for the last space run one after the
  other, so exactly one gets 409 (testing CHK005: integration test with two parallel uploads).
- **409 body**: `ProblemDetails` with `quotaBytes`, `usedBytes` and `remainingBytes`, in bytes. The
  frontend formats the numbers with the same helper as the usage bar [ux CHK008].
- **Orphaned objects**: a crash between steps 3 and 4 leaves an object without a row. That costs
  storage, not quota, and no one can reach it. A cleanup sweep is out of scope and noted in the spec.

**Rationale**: Storing first means a row always points to an object that exists, so the scan job never
finds a missing file. The advisory lock keeps the check and the insert atomic without locking the
`Courses` row, which other use cases update.

**Alternatives considered**:
- Insert the row first, then upload: a crash leaves a `Pending` row that blocks quota and can never be
  scanned.
- `SERIALIZABLE` isolation on the sum: works, but needs retries on serialization failures.

## R6. Virus scanning with ClamAV (FR-005, User Story 1 AC4–AC6)

**Decision**:
- **Scanner**: `IMalwareScanner.ScanAsync(Stream, CancellationToken)` in
  `Application/Common/Interfaces`, returning `Clean`, `Infected(signature)` or throwing when the scanner
  can't be reached. 014 reuses it for avatars.
- **Client**: a small `ClamAvScanner` in `Infrastructure/Scanning` that speaks clamd's `INSTREAM`
  protocol over TCP (`zINSTREAM\0`, 4-byte length-prefixed chunks, a zero-length end, then the reply
  `stream: OK` or `stream: <name> FOUND`). Settings `ClamAv:{Host, Port, TimeoutSeconds}`. Its
  `StreamMaxLength` in clamd must allow 25 MB, set in `compose.yaml`.
- **Job**: `ScanCourseMaterialJob(Guid MaterialId)` (an `IJob`, IDs only), scheduled when the upload
  saves. Registered with `AddJob<..>(maxAttempts: 10)`, so Hangfire retries with growing delays. The
  handler is idempotent:
  - The material is missing or not `Pending`: do nothing.
  - **Clean**: `material.MarkClean(now)`, publish `MaterialAdded` (R7), save.
  - **Infected**: `material.MarkInfected(now)`, schedule `DeleteStoredFileJob(key)`, publish
    `MaterialRejected` to the uploader, save. The signature name goes to the log, not to users.
  - **Scanner down**: throw, so the job retries. The material stays `Pending` and hidden (AC6).
- **Fail-closed** [security CHK008]: `Clean` is the only status students can list or download, and it
  is set only by this handler after a `stream: OK` reply.
- **Lost or exhausted jobs**: a recurring job `materials.rescan-pending` (every 10 minutes) schedules a
  scan for each `Pending` material older than 10 minutes and logs an error for each one older than 24
  hours (Edge Cases). This covers a crash between the commit and the hand-off to Hangfire (015's
  outbox rule) and jobs that used up their retries.
- **Signatures** [security CHK009, CHK010]: the `clamav/clamav` image runs `freshclam` itself. Re-scanning
  files that were already Clean after a signature update is out of scope.
- **SC-001** (available within 2 minutes) [testing CHK001]: the job runs right after the commit; a
  10 MB scan takes seconds. Only a scanner outage delays it, which the retries and the 10-minute sweep
  then cover.

**Rationale**: One small TCP client avoids an unmaintained NuGet package (`nClam` targets .NET Standard
and hasn't changed in years). Scanning from storage, not from the request, keeps the upload fast and
lets the job retry on its own.

**Alternatives considered**:
- Scanning during the request: the upload would wait for ClamAV and fail when it's down.
- ClamAV's REST wrappers: one more container with no gain.

## R7. Notifications (FR-008)

**Decision**: published through 011's `INotificationPublisher` in the same unit of work as the change.
The types and payloads already exist from 011.

| Event | Type | Recipients | Payload | Combine |
|-------|------|------------|---------|---------|
| A scan marks a material Clean | `MaterialAdded` | Active-enrollment students | `MaterialAddedPayload(courseId, courseTitle, 1, title or file name)` | `material-added:{courseId}` (5 minutes, 011 FR-008) |
| An FAQ entry is added or edited | `FaqUpdated` | Active-enrollment students | `CourseContentPayload(courseId, courseTitle, question)` | none |
| A scan marks a material Infected | `MaterialRejected` | the uploader | `CourseContentPayload(courseId, courseTitle, file name)` | none |

- Deleting materials and deleting or reordering FAQ entries send nothing (US4 AC2).
- **Emails**: three new templates next to `SessionScheduledEmail` in `Application/Notifications/Emails`
  (`MaterialAddedEmail`, `FaqUpdatedEmail`, `MaterialRejectedEmail`), in en, ro and ru, with a link to
  `/courses/{id}?tab=materials` (or `?tab=faq` for FAQ). Opt-out works as for other types.
- A `CourseContentNotifier` in `Application/Notifications/Services` builds the three requests, as
  `SessionChangeNotifier` does for sessions.
- The frontend's notification target for `FaqUpdated` changes from `materials` to `faq`.

## R8. Access rules (FR-006, Roles & Access)

**Decision**: one shared check, `CourseContentAccess`, in `Application/Courses/Services`, used by every
012 handler:

| Caller | Read (list, download, FAQ) | Change |
|--------|---------------------------|--------|
| Admin | yes | yes, unless Archived |
| The course's teacher | yes | yes, unless Archived |
| Student with an Active enrollment | Clean materials and the FAQ | 403 |
| Anyone else, and missing courses | 404 | 404 |

- Changes on an Archived course return 409 `CourseArchived`. Reading stays allowed (001 FR-009).
- A Draft course has no enrolled students, so only staff read it.
- Hiding existence with 404 follows the spec. 003's session list returns 403 in the same case; that
  difference is left as it is.

## R9. Downloads (FR-007)

**Decision**:
- `GET .../materials/{materialId}/download` checks access, then returns
  `{ url, expiresAt }` with a URL signed for 5 minutes.
- **Only `Clean` materials** can be downloaded, by anyone, staff included. `Pending` and `Infected`
  return 409 `NotAvailable` for staff, and 404 for students (who can't see them).
- **Headers** [security CHK005, ux CHK005]: the signed URL sets `Content-Disposition: attachment` with a
  safe file name (RFC 6266 `filename*`, control characters and quotes removed), and the stored content
  type. Every type is downloaded, images included; in-browser previews are out of scope. S3 signed URLs
  can't add `X-Content-Type-Options: nosniff`, but `attachment` keeps the browser from rendering the
  file as a page.
- **Lost access during the 5 minutes** [security CHK006]: accepted. A URL issued before a withdrawal
  still works until it expires.
- **File names** [security CHK003]: stored as uploaded after trimming, removing control characters and
  path parts (`..`, `/`, `\`), and cutting to 255 characters. The frontend shows them as text, never as
  HTML.

## R10. Deleting materials (User Story 3)

**Decision**:
- `DELETE` removes the row and schedules `DeleteStoredFileJob(key)` in the same unit of work. The job
  deletes the object and retries if storage is down. Deleting an object that is already gone counts as
  success.
- Infected materials keep their row for history (Edge Cases); their object is deleted at once by the same
  job. A staff member can still delete the row.
- **Versions and backups** [privacy CHK005]: the bucket must not have versioning turned on. Provider
  backups follow the provider's retention policy; `docs/` says so.

## R11. FAQ (User Story 4)

**Decision**:
- `CourseFaqItem` with `SortOrder` (int). New entries go to `max + 1`.
- **Reorder** takes the full list of IDs. If the set differs from the course's entries (missing, extra
  or repeated IDs), it returns 400 `OrderMismatch`. Otherwise `SortOrder` is rewritten as 0, 1, 2…
  in one save.
- **Answer Markdown** [security CHK011]: stored as written and rendered on the client by the existing
  `MarkdownContent` component, which allows only http, https, mailto and relative links and renders no
  raw HTML, the same rule as course descriptions.
- **Limit**: at most 100 entries per course (`FaqLimitReached`, 409). The spec sets none; this keeps the
  reorder request and the accordion bounded. Accepted 2026-12-06 (FR-010).
- **Concurrent edits**: last write wins, as for course details.

## R12. Course content and Archived courses (FR-009, Edge Cases)

**Decision**:
- `ICourseRepository.HasContentAsync` also counts materials **and FAQ entries**, so a Draft with either
  can't be deleted (001 FR-014a). FR-009 names only materials, but the foreign keys are `Restrict`, so a
  Draft with FAQ entries couldn't be deleted anyway. The spec gets a note.
- Every change command calls the course's existing `EnsureNotArchived` rule through
  `CourseContentAccess` and returns `CourseArchived` (409).

## R13. Frontend (Frontend Experience)

**Decision**:
- **Management page (007)**: two new tabs, `materials` and `faq`, after `students`. The notification
  links already point to `?tab=materials`.
- **Student course view**: two new sections, Materials and FAQ, below the sessions.
- **Upload** [ux CHK001, CHK002]:
  - A drop zone with a file picker. It states the allowed types, 25 MB and the remaining quota before
    files are chosen.
  - Files are checked on the client first (extension and size), then sent two at a time.
  - Each file has its own row with a progress bar, a Cancel button and its own error.
  - Progress needs `XMLHttpRequest`, so `lib/api-client.ts` gets an `upload(path, formData, { onProgress,
    signal })` function that reuses the same token and refresh logic. Components still never call the
    network directly (Principle VII).
- **Scanning** [ux CHK003]: a "Scanning" badge. While any material is Pending, the list refetches every
  5 seconds. Rejected files show "Rejected: a threat was found in this file. It was deleted."
- **Lists** [ux CHK004]: newest first, with a file-type icon (lucide), title or file name, size
  (formatted with `Intl.NumberFormat` in KB or MB) and upload date. Staff also see the status and a
  usage bar ("120 MB of 1 GB").
- **Open** [ux CHK005]: the "Download" button asks for the signed URL and starts the download.
- **FAQ**: a `<details>` accordion for readers. Staff edit in a form with the existing Markdown editor
  and reorder with "Move up" and "Move down" buttons, which work from the keyboard [ux CHK006]. Each
  move sends the full order.
- **Empty states** [ux CHK007]: "No materials yet" and "No questions yet". Staff also get the add
  action.
- **Accessibility** [ux CHK009]: the same rules as 007's tabs. The drop zone works as a button, and each
  progress bar has `role="progressbar"` with a label.
- **Translations**: `materials.*` and `faq.*` keys in en, ro and ru.

## R14. Local services, platform and tests (Platform Work, SC-002, SC-003)

**Decision**:
- **compose.yaml** (Platform):
  - `minio` (`cgr.dev/chainguard/minio`, since `minio/minio` is no longer on Docker Hub; ports 9000 and 9001, bound to 127.0.0.1) with a volume.
  - `clamav` (`clamav/clamav:stable`, port 3310 on 127.0.0.1). It needs about 1.5 GB of memory and a few
    minutes for its first signature download, and its health check waits for clamd. Its
    `StreamMaxLength` is raised to 26 MB.
- **AppHost**: `AddExternalService` for MinIO and ClamAV, as for LiveKit and Mailpit.
- **.env.example and docs/**: the `MINIO_ROOT_*` values for local use, and the `Storage:*` and
  `ClamAv:*` settings for each provider.
- **Health checks**: `StorageHealthCheck` (bucket reachable) and `ClamAvHealthCheck` (`PING` → `PONG`),
  both reporting **Degraded**, not Unhealthy, so a scanner outage doesn't take the API down.
- **Audit** [security CHK012]: structured log events `MaterialUploaded`, `MaterialDeleted`,
  `MaterialInfected` and `MaterialScanOverdue`, with the material, course and user IDs. File names are
  not logged (they can hold personal data) [privacy CHK001]. No audit table.
- **Tests** [testing CHK002, CHK003, CHK006]:
  - Unit tests: the type detector with a sample per row of the R4 table and each mismatch, the domain
    entities, each handler (including a fake scanner returning Clean, Infected or throwing), the
    validators, the endpoints, and the clamd protocol client against a fake TCP listener.
  - Integration tests (Testcontainers): the repositories and the quota race on PostgreSQL;
    `S3FileStorage` against **MinIO** and `AzureBlobFileStorage` against **Azurite**, running the same
    test class for both (SC-003).
  - **EICAR** (SC-002): an integration test with the `clamav/clamav` container. It's slow to start, so
    it's in a separate test class with the `RequiresClamAv` trait, run before merging and in quickstart
    §4. The unit test with the fake scanner proves an Infected file is never listed or downloadable.

## Open points for the spec owner

Points 1–3 were accepted on 2026-12-06 and are in the spec (Clarifications, FR-001, FR-009, FR-010).

1. **R1**: the HLS playlist method moves to 013. FR-001 gets a note.
2. **R11**: the limit of 100 FAQ entries per course.
3. **R12**: FAQ entries also block deleting a Draft course.
4. **Privacy** [privacy CHK002–CHK004]: the storage provider is a processor, and the region is chosen
   by whoever deploys. Materials stay until staff delete them, including after archiving.
   `UploadedById` stays after the uploader's account is deactivated (005 deactivates and never
   deletes). Documented in `docs/`; a retention rule would be its own feature.
