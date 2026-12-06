# Feature Specification: Course Materials and FAQ

**Feature Branch**: `012-course-materials` (not created yet)

**Created**: 2026-12-04

**Status**: Draft

**Input**: Flow modeling, 2026-12-04: "As a teacher I can attach documents to course, to add FAQ, to plan a
new live session in case needed with notification to students, with explanations". The session part is
covered by 003 FR-014 and FR-015; this spec covers documents and the FAQ. No file storage exists today.

**Depends on**:
- [001-course-management](../001-course-management/spec.md): ownership; no changes on Archived courses.
- [002-enrollments](../002-enrollments/spec.md): Active enrollment grants access.
- [011-notifications](../011-notifications/spec.md): `MaterialAdded`, `FaqUpdated`, `MaterialRejected`.
- [015-background-jobs](../015-background-jobs/spec.md): virus scanning.

**Used by**: [013-session-recordings](../013-session-recordings/spec.md) and
[014-user-profiles](../014-user-profiles/spec.md) reuse `IFileStorage`.

## Clarifications

### Session 2026-12-04

- Q: Who can see documents? → A: Students with an Active enrollment, the owning teacher and admins.
- Q: Where are files stored? → A: S3-compatible storage. MinIO in docker compose locally, switchable to AWS S3 or Azure Blob Storage by configuration. (RustFS later replaced MinIO locally; see Implementation Notes.)
- Q: Which files? → A: Office documents, PDFs and images, at most 25 MB each. No video.
- Q: Course-level or per session? → A: Whole course only.
- Q: Is the FAQ public? → A: No. It is added during the course and is for enrolled students only.
- Q: Are students notified about new materials and FAQ entries? → A: Yes, in the app and by email (opt-out applies).
- Q: Are uploads virus-scanned? → A: Yes, with ClamAV, before students can see them.
- Q: Is there a storage limit per course? → A: Yes, 1 GB by default, configurable.

### Session 2026-12-06

Decisions from planning (research.md), accepted by the spec owner:

- Q: Does `IFileStorage` ship the HLS playlist method now? → A: No. It moves to 013, which has the segment layout to sign (research R1).
- Q: Do FAQ entries count as course content? → A: Yes. A Draft course with materials or FAQ entries can't be deleted (research R12).
- Q: Is there a limit on FAQ entries? → A: Yes, 100 per course (research R11).
- Q: What do staff get when they download a file that isn't Clean? → A: 409 `NotAvailable`. Students get 404, because they can't see such files (research R9).
- Q: What happens to a request body over 25 MB? → A: The server cuts it off with 413 before reading it in full; a file over 25 MB inside a smaller body gets 400 (research R3).
- Q: Is the bucket created at startup everywhere? → A: Only when `Storage:CreateBucketOnStartup` is on (Development by default). In other environments the operator creates it.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Upload materials (Priority: P1)

The owning teacher uploads documents to the course. Each is scanned, then becomes visible to students.

**Why this priority**: Course documents are core teaching content.

**Independent Test**: Upload a PDF as the owner; it shows as "Scanning", then "Available"; an enrolled
student gets one notification and can open it.

**Acceptance Scenarios**:

1. **Given** the owner or an Admin on a non-Archived course, **When** they upload an allowed file of at most 25 MB with an optional title and description, **Then** 201 and the material is stored with `ScanStatus = Pending`.
2. **Given** a file over 25 MB, or with a type outside the allowed list (checked by extension **and** detected content type), **Then** 400 with the reason.
3. **Given** an upload that would push the course over its quota, **Then** 409 with the remaining space.
4. **Given** the scan finds the file clean, **Then** it becomes `Clean`, visible to students, and students get `MaterialAdded` (combined per 011 FR-008).
5. **Given** the scan finds malware, **Then** the file is deleted from storage, the material is marked `Infected`, and the uploader gets `MaterialRejected`.
6. **Given** the scanner is unavailable, **Then** files stay `Pending` and are retried; they are never shown to students unscanned.

---

### User Story 2 - Open materials (Priority: P1)

Students and staff list the course's materials and open them.

**Independent Test**: As an enrolled student, list materials and open one through its short-lived link.

**Acceptance Scenarios**:

1. **Given** a Student with an Active enrollment, **Then** the list shows only `Clean` materials, with title, file name, type, size and upload date.
2. **Given** the owner or an Admin, **Then** the list also shows Pending and Infected items with their status, and the course's storage usage.
3. **Given** a download request, **Then** after the access check the API returns a signed URL valid for 5 minutes.
4. **Given** a student without an Active enrollment, another teacher, or a guest, **Then** 404.

---

### User Story 3 - Remove materials (Priority: P2)

**Acceptance Scenarios**:

1. **Given** the owner or an Admin, **When** they delete a material, **Then** it is removed from the list and storage, and its size no longer counts toward the quota.

---

### User Story 4 - FAQ (Priority: P2)

The owner adds, edits, reorders and removes question-and-answer entries during the course. Enrolled
students read them.

**Independent Test**: Add an FAQ entry as the owner; an enrolled student sees it in an accordion and
gets one notification.

**Acceptance Scenarios**:

1. **Given** the owner or an Admin on a non-Archived course, **When** they add an entry (question 1–300 characters, Markdown answer 1–4000), **Then** it is added at the end and students get `FaqUpdated`.
2. **Given** an edit, **Then** students get `FaqUpdated`; deleting or reordering sends nothing.
3. **Given** reorder with the full list of IDs in the new order, **Then** the order is saved.
4. **Given** a Student with an Active enrollment, **Then** they see the FAQ as an accordion with safely rendered Markdown.
5. **Given** anyone else, **Then** 404.

### Edge Cases

- A course is archived: materials and FAQ become read-only; Active-enrollment students keep access (001 FR-009).
- Two uploads race for the last quota space: the quota check and the insert happen in one transaction, so one of them gets 409.
- A file named `report.pdf.exe`: rejected by extension. A `.pdf` whose content is an executable: rejected by content type.
- Pending files older than 24 hours raise an error log for operators.
- Infected materials still count as rows for history but not toward the quota.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Application layer MUST define `IFileStorage` (put, delete, signed read URL). The signed URL for HLS playlists is added by 013. Infrastructure MUST provide an S3 implementation (S3-compatible servers such as RustFS, and AWS S3) and an Azure Blob implementation, chosen by `Storage:Provider`.
- **FR-002**: Files MUST NOT be stored in PostgreSQL. Storage keys MUST be generated by the server (`courses/{courseId}/materials/{materialId}`), never taken from the file name.
- **FR-003**: Allowed types: pdf, doc, docx, xls, xlsx, ppt, pptx, png, jpg/jpeg, gif, webp. Maximum 25 MB. Both the extension and the detected content type MUST match the list.
- **FR-004**: Each course MUST have a quota, default 1 GB (`Storage:CourseQuotaBytes`), counting Pending and Clean materials only. Recordings (013) don't count.
- **FR-005**: Every upload MUST be scanned by ClamAV through a 015 job. Only `Clean` materials MUST be listed to students or downloadable by them.
- **FR-006**: Materials and FAQ MUST be readable by Active-enrollment students, the owning teacher and Admins, and changeable only by the owning teacher and Admins while the course is not Archived.
- **FR-007**: Downloads MUST use signed URLs valid for 5 minutes, issued after the access check.
- **FR-008**: Adding clean materials and adding or editing FAQ entries MUST notify Active-enrollment students through 011.
- **FR-009**: Materials and FAQ entries count as course content for 001 FR-014a (a Draft with either can't be deleted).
- **FR-010**: A course MUST have at most 100 FAQ entries.

### Key Entities

- **CourseMaterial** (NEW, Domain): `Id`, `CourseId`, `Title?`, `Description?`, `FileName`, `ContentType`, `SizeBytes`, `StorageKey`, `ScanStatus`, `UploadedById`, `UploadedAt`, `ScannedAt?`.
- **ScanStatus** (NEW enum): Pending, Clean, Infected.
- **CourseFaqItem** (NEW, Domain): `Id`, `CourseId`, `Question`, `Answer` (Markdown), `SortOrder`, `CreatedAt`, `UpdatedAt`.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Upload, delete materials | ✅ | own only | ❌ | course.TeacherId == current user |
| List and open materials | ✅ | own only | Active enrollment | Clean only for students |
| Add, edit, reorder, delete FAQ | ✅ | own only | ❌ | |
| Read FAQ | ✅ | own only | Active enrollment | |

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `POST /api/courses/{id}/materials` (multipart) | Owner, Admin | 201 | 400 type or size, 403, 404, 409 archived or quota, 413 body over 25 MB + 64 KB |
| `GET /api/courses/{id}/materials` | Readers | 200 list (+ usage for staff) | 404 |
| `GET /api/courses/{id}/materials/{materialId}/download` | Readers | 200 `{url, expiresAt}` | 404, 409 not Clean (staff only) |
| `DELETE /api/courses/{id}/materials/{materialId}` | Owner, Admin | 204 | 403, 404, 409 archived |
| `GET /api/courses/{id}/faq` | Readers | 200 ordered list | 404 |
| `POST /api/courses/{id}/faq` | Owner, Admin | 201 | 400, 403, 404, 409 archived or 100 entries reached |
| `PUT /api/courses/{id}/faq/{itemId}` | Owner, Admin | 204 | 400, 403, 404, 409 |
| `PUT /api/courses/{id}/faq/order` | Owner, Admin | 204 | 400 IDs don't match, 403, 404, 409 |
| `DELETE /api/courses/{id}/faq/{itemId}` | Owner, Admin | 204 | 403, 404, 409 |

## Data & Migrations

- **New or changed data**: `CourseMaterials`, `CourseFaqItems`, foreign keys to Courses with Restrict.
- **Existing data**: none.
- **Retention / deletion**: materials stay until deleted by staff. Infected files are removed from storage at once.

## Platform Work

- RustFS (S3-compatible) in `compose.yaml` and AppHost. The API creates the bucket at startup when `Storage:CreateBucketOnStartup` is on (Development); elsewhere the operator creates it.
- ClamAV (`clamav/clamav`) in `compose.yaml` and AppHost.
- `Storage:*` and `ClamAv:*` settings in `.env.example` and `docs/`.

## Frontend Experience

- **Screens / routes affected**: Materials and FAQ tabs on the management page (007); Materials and FAQ sections on the student course view.
- **Who sees it**: per Roles & Access.
- **Empty / loading / error states**: drag-and-drop with progress; per-file errors (type, size, quota); "Scanning" badge; storage usage bar for staff; "No materials yet".
- **Localization**: en, ro, ru.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A clean 10 MB PDF is available to students within 2 minutes of upload.
- **SC-002**: The EICAR test file is never downloadable by a student (tested).
- **SC-003**: Switching from the local S3 server (RustFS) to AWS S3 needs configuration changes only.

## Assumptions

- Uploads go through the API (streamed), not directly from the browser to storage; the plan may revisit this.
- Thumbnails and in-browser previews are out of scope.

## Implementation Notes

- **Platform** (2026-12-06):
  - **RustFS replaced MinIO** for local storage. plan.md, research.md and tasks.md still describe the original MinIO setup.
    - Compose runs `rustfs/rustfs:1.0.7` as its own user (10001), with the console on `http://localhost:9001/rustfs/console/`, logs on stdout, and the health check `curl -fsS /health/ready`. The credentials are `RUSTFS_ACCESS_KEY` and `RUSTFS_SECRET_KEY`, and the AppHost lists it as `rustfs`.
    - The integration tests start the same image with the generic Testcontainers `ContainerBuilder` (`RustFsFixture`); Testcontainers has no RustFS module.
    - Switching uncovered a bug that MinIO had hidden: with a `ServiceURL`, the AWS SDK took the bucket location from the machine's AWS profile instead of `Storage:S3:Region`. RustFS refused the mismatched location constraint. `EnsureBucketAsync` now sends `BucketRegionName = Storage:S3:Region`.
    - Earlier, MinIO ran `cgr.dev/chainguard/minio:latest` as root, because `minio/minio` is no longer on Docker Hub.
- **Backend**:
  - The 011 contract sends one combined `MaterialAdded` email after the 5-minute combine window, which tasks.md didn't cover. `NotificationRequest` gained `AfterCombineWindow` (`NotificationFollowUp.Of<TJob>`): when the publisher creates a new combinable notification, it schedules that job at `now + CombineWindow`. `SendMaterialAddedEmailJob` then sends one email with the final count, if the student still has email notifications on. `INotificationPublisher.QueueEmail` became public for it.
  - `PUT …/faq/order` doesn't clash with the item routes, because those are constrained to `{ItemId:guid}`.
  - **Fixes from the quickstart run**:
    - The download endpoint returned `Uri.ToString()`, which unescapes the signed query. A file name with spaces gave a URL with a raw space and quotes in it. It now returns `AbsoluteUri`.
    - A body over 25 MB + 64 KB got a generic 400: Kestrel's limit fires inside FastEndpoints' form binding, which reports it as "malformed form data". An endpoint filter now answers 413 `PayloadTooLarge` from `Content-Length` before the form is read. The server may close the connection before the client has sent everything, so a client can see a dropped connection instead of the 413. The frontend checks the 25 MB limit before uploading, so users never reach this.
  - **Known gap**: if the API crashes between storing the object and inserting its row, the object stays without a row. 012 has no cleanup sweep for this.
  - The virus signature name is logged at Warning by the scan job only, never by request handling or to users (research R6, R14). File names and signed URLs aren't logged.
- **Frontend**:
  - The download and delete mutations are in `features/materials/hooks/use-material-actions.ts`, not `use-material-mutations.ts`.
  - A failed download shows an inline error with "Try again" in the row instead of a toast, because the toast component has no action button.
  - The Materials and FAQ sections appear in `CourseStudentView` only for an Active enrollment; anyone else would get 404 from the API.
- **Verification** (2026-12-06):
  - Backend: unit (1606), architecture (26) and integration (165, including the two `RequiresClamAv` tests with ClamAV running) tests.
  - Frontend: 237 tests, lint and build.
  - [quickstart.md](./quickstart.md) was run against the local API with throwaway accounts. The local database first needed `dotnet ef database update`; the quickstart's claim that the API migrates at startup was wrong and is fixed.
    - **1**: a PDF and a PNG were Clean within 1–8 s.
    - **2, 3**: an `.exe` and the EICAR string renamed to `.pdf` got 400 `ContentMismatch`, and a `.js` file got `ExtensionNotAllowed`. A 26 MB body got 413 `PayloadTooLarge` (once the connection dropped first, as described above).
    - **4**: with ClamAV stopped, an upload stayed Pending. It turned Clean 20 s after ClamAV was started again.
    - **5**: with `Storage__CourseQuotaBytes=20000`, an upload past the quota got 409 `QuotaExceeded` with `quotaBytes`, `usedBytes` and `remainingBytes`, and the usage didn't change.
    - **6–9**: the student saw only Clean files and no usage. The signed URL returned the same bytes with `attachment; filename="Week 1 slides.pdf"; filename*=UTF-8''…` and `application/pdf`. Student upload and delete got 403. The non-enrolled user got 404 for the list, the download and the FAQ. After a delete, the object was gone at once, and a second delete got 404.
    - **10**: three FAQ entries were added, one was edited and the last was moved up, and the order held. Missing or repeated IDs got 400 `OrderMismatch`. The student got 4 `FaqUpdated` notifications (3 adds and 1 edit), none for the reorder.
    - **11**: after archiving, list, download and FAQ reads worked, and every change got 409 `CourseArchived`.
    - **12**: 9 uploads over about 5 minutes gave the student one `MaterialAdded` notification (count 9) and one email, "9 new materials", sent when the window closed and linking to `?tab=materials`.
    - **13, in the browser** (throwaway teacher and student, 1024 px wide): the Materials tab showed usage, the drop zone, a refused file type in the queue, upload progress then Scanning then Clean, Download, and Delete with confirmation. The FAQ tab showed the empty-field messages and handled add, edit, move up and down (the order held after reload) and delete with confirmation. The student saw only Download (no status, usage or Delete), the accordion opened, and `?tab=faq` scrolled to the FAQ. In ro and ru every 012 text was translated, and sizes used local units ("КБ", "ГБ").
    - **Fixes from the browser check**:
      - `formatBytes` showed "1,024 MB left" when rounding reached 1024; it now moves up a unit ("1 GB").
      - The course management tab row showed a 1 px vertical scrollbar (older than 012, made visible by the extra FAQ tab); it now has `overflow-y-hidden`.
    - **Not fixed**: Romanian uses the informal form in course, session and FAQ texts and the formal form in invitation, notification and Materials texts. The mix predates 012.
