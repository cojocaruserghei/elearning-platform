---

description: "Task list for 019: course cover image"
---

# Tasks: Course Cover Image

**Input**: Design documents from `/specs/019-course-cover-image/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (course-cover-api.md, ui.md), quickstart.md

**Tests**: Included. Constitution Principle VI expects domain, handler, validator and endpoint tests, and
research R10 lists them, including Vitest tests for the new frontend components.

**Organization**: Tasks are grouped by user story so each story can be built and checked on its own.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: US1–US3 from spec.md
- Paths are from the repository root; the frontend root is `frontend/education-platform-web/`

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: A green baseline and the one new dependency

- [X] T001 Record the baseline: `dotnet build EducationPlatform.slnx`, unit tests, and `npm test` in frontend/education-platform-web pass; note the counts in the Notes section of specs/019-course-cover-image/tasks.md
- [X] T002 Add `react-easy-crop` (latest stable, MIT) to frontend/education-platform-web/package.json with `npm install react-easy-crop`. Check its keyboard support and note in the Notes section whether research R2's arrow-key fallback is needed

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Cover data on `Course`, storage keys, rules and URL building, which every story uses

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

### Tests for the foundation

- [X] T003 [P] Domain tests in tests/EducationPlatform.UnitTests/Domain/Entities/CoverCropAreaTests.cs:
  - Accept exactly 640 × 360 and 1920 × 1080.
  - Accept a 1% ratio difference.
  - Refuse negative X or Y, sizes below the minimum, and a non-16:9 ratio.
  - These are the rules of data-model.md `CoverCropArea.X`, `CoverCropArea.Y`, `CoverCropArea.Width`, `CoverCropArea.Height` and `CoverCropArea.ratio`.
- [X] T004 [P] Domain tests in tests/EducationPlatform.UnitTests/Domain/Entities/CourseCoverTests.cs:
  - `StartCoverUpload` sets data-model.md `Course.PendingCoverUploadId`, `Course.PendingCoverCrop` and `Course.CoverUploadStatus` (Scanning), and returns the replaced upload.
  - `CompleteCoverUpload` only for the pending upload: it sets `Course.CoverId` and returns the previous one; a stale ID changes nothing.
  - `RejectCoverUpload` sets Rejected and keeps `Course.CoverId`.
  - `RemoveCover` clears everything.
  - `Rejected` stays after `RejectCoverUpload` and is cleared by `StartCoverUpload` (back to Scanning) and by `RemoveCover`.
  - Each works in Draft, Published and Archived (research R8), and each sets `UpdatedAt`.

### Implementation of the foundation

- [X] T005 [P] Add `CourseCoverUploadStatus { Scanning = 1, Rejected = 2 }` in src/EducationPlatform.Domain/Enums/CourseCoverUploadStatus.cs (data-model.md `CourseCoverUploadStatus`)
- [X] T006 [P] Add the `CoverCropArea` record with a validating factory (throws `ArgumentException`) in src/EducationPlatform.Domain/Entities/CoverCropArea.cs, enforcing data-model.md `CoverCropArea.X`, `CoverCropArea.Y`, `CoverCropArea.Width`, `CoverCropArea.Height` and `CoverCropArea.ratio`
- [X] T007 Add the cover fields and the methods `StartCoverUpload`, `CompleteCoverUpload`, `RejectCoverUpload` and `RemoveCover` to src/EducationPlatform.Domain/Entities/Course.cs:
  - The fields are data-model.md `Course.CoverId`, `Course.PendingCoverUploadId`, `Course.PendingCoverCrop` and `Course.CoverUploadStatus`.
  - The methods don't call `EnsureNotArchived` (research R8).
  - Depends on T005 and T006.
- [X] T008 Map the new fields in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseConfiguration.cs:
  - `PendingCoverCrop` as four int columns (`PendingCoverCropX/Y/Width/Height`).
  - `CoverUploadStatus` as an int with a check constraint (1, 2).
  - A filtered index on `PendingCoverUploadId`.
  - data-model.md `Course.xmin` as `IsRowVersion()`, as in CourseSessionConfiguration.cs.
  - Depends on T007.
- [X] T009 Generate the migration `AddCourseCover` in src/EducationPlatform.Infrastructure/Persistence/Migrations/ (`dotnet ef migrations add AddCourseCover`), and check it adds only the columns, the check constraint and the index (data-model.md Migration). Depends on T008.
- [X] T010 [P] Add `CourseCoverOriginal(courseId, uploadId)`, `CourseCover(courseId, coverId, size)` and `CourseCoversPrefix(courseId)`, `CourseCoverPrefix(courseId, coverId)` (ending with '/') to src/EducationPlatform.Application/Common/Storage/StorageKeys.cs (data-model.md Stored files). Add tests in tests/EducationPlatform.UnitTests/Application/Common/StorageKeysTests.cs (or the existing storage key tests).
- [X] T011 [P] Add `CourseCoverRules` in src/EducationPlatform.Application/Courses/Covers/CourseCoverRules.cs and `CourseCoverOptions` (+ an options validator) in src/EducationPlatform.Application/Courses/Covers/CourseCoverOptions.cs. They hold data-model.md `CourseCoverRules.MaxBytes`, `CourseCoverRules.MinWidth`, `CourseCoverRules.MinHeight`, `CourseCoverRules.MaxPixels`, `CourseCoverRules.CardSize`, `CourseCoverRules.BannerSize`, `CourseCoverRules.ContentType`, `CourseCoverOptions.SignedLinkMinutes`, `CourseCoverOptions.PublicCacheSeconds` and `CourseCoverOptions.PendingRescanAfterMinutes`.
- [X] T012 Add `CourseCoverUrls` in src/EducationPlatform.Application/Courses/Covers/CourseCoverUrls.cs:
  - `For(courseId, coverId, courseStatus, size)` returns null without a cover.
  - For a Published course it returns the relative path `/api/public/course-covers/{courseId}/{coverId}/{card|banner}`.
  - Otherwise it returns `IFileStorage.GetStreamUrl` for data-model.md `CourseCoverOptions.SignedLinkMinutes` (research R5).
  - Tests go in tests/EducationPlatform.UnitTests/Application/Courses/Covers/CourseCoverUrlsTests.cs.
  - Depends on T010 and T011.
- [X] T013 Handle course concurrency conflicts now that `Course` has `xmin` (research R7):
  - In each command handler that saves a `Course` (UpdateCourseDetails, PublishCourse, UnpublishCourse, ReassignCourseTeacher, RestoreCourse, DeleteCourse under src/EducationPlatform.Application/Courses/UseCases/Commands/), catch `ConcurrencyConflictException`, re-read the course and retry once. ArchiveCourse already handles it; keep its behaviour.
  - Add one test per handler for the retry in its existing tests file under tests/EducationPlatform.UnitTests/Application/Courses/.
  - Depends on T008.
- [X] T014 [P] Register `CourseCoverOptions` (section `CourseCovers`) and its validator in a new src/EducationPlatform.Infrastructure/Courses/CourseCoverServiceCollectionExtensions.cs, and call it from src/EducationPlatform.Infrastructure/DependencyInjection.cs. Use `ProfileServiceCollectionExtensions.cs` as the model.

**Checkpoint**: The build passes, the migration applies, and existing tests stay green.

---

## Phase 3: User Story 1 - Teacher sets a cover image for their course (Priority: P1) 🎯 MVP

**Goal**: The owner chooses a picture, frames it at 16:9, and saves. It is scanned and cropped, then
shown on the course page. The owner can replace or remove it (FR-001–FR-007, FR-009 for the course page,
FR-010, FR-014).

**Independent Test**: quickstart S1. As T1, set, replace and remove A's cover; refused files show their
messages; EICAR is rejected; a phone photo is upright and has no GPS data.

### Tests for User Story 1

- [X] T015 [P] [US1] Validator tests in tests/EducationPlatform.UnitTests/Application/Courses/Covers/UploadCourseCoverCommandValidatorTests.cs:
  - An empty file is refused.
  - A file over data-model.md `CourseCoverRules.MaxBytes` is refused.
  - The crop rules of data-model.md `CoverCropArea.Width`, `CoverCropArea.Height` and `CoverCropArea.ratio` are checked.
- [X] T016 [P] [US1] Handler tests in tests/EducationPlatform.UnitTests/Application/Courses/Covers/UploadCourseCoverCommandHandlerTests.cs:
  - The owner gets Scanning: the original is stored under `StorageKeys.CourseCoverOriginal`, `ProcessCourseCoverJob` is enqueued, and the save happens.
  - Another teacher or a student gets `Forbidden`; an unknown course gets `NotFound`.
  - A file that isn't JPEG, PNG or WebP by content gets `UnsupportedType`.
  - A replaced pending upload has its original deleted.
  - A `ConcurrencyConflictException` on the first save re-reads the course and retries once; a second conflict returns the existing conflict handling (research R7).
- [X] T017 [P] [US1] Handler tests in tests/EducationPlatform.UnitTests/Application/Courses/Covers/RemoveCourseCoverCommandHandlerTests.cs:
  - The owner's remove clears the cover and enqueues the delete of the old cover folder.
  - No cover → success, no job.
  - `Forbidden` and `NotFound` as above.
  - A `ConcurrencyConflictException` on the first save retries once (research R7).
- [X] T018 [P] [US1] Job tests in tests/EducationPlatform.UnitTests/Application/Courses/Covers/ProcessCourseCoverJobHandlerTests.cs, with a fake scanner and processor and `ProcessAvatarUploadJobHandlerTests` as the model:
  - Clean: both sizes are stored, the cover is completed, and the original and the previous cover folder are deleted.
  - Infected, unreadable, format mismatch or crop out of bounds: Rejected, and the original is deleted.
  - ClamAV unreachable: it throws.
  - A stale upload: only the original is deleted.
  - A concurrency conflict: the files are kept only if they became the cover.
- [X] T019 [P] [US1] Image tests in tests/EducationPlatform.UnitTests/Infrastructure/Images/SkiaCourseCoverImageProcessorTests.cs, on generated pictures:
  - The card and banner come out at exactly data-model.md `CourseCoverRules.CardSize` and `CourseCoverRules.BannerSize`.
  - The crop area is honoured (check a coloured quadrant).
  - EXIF orientation is applied.
  - Metadata is gone.
  - Over data-model.md `CourseCoverRules.MaxPixels` → refused; an area outside the picture (including a picture smaller than 640 × 360 sent by a modified client, research R3) → refused.
- [X] T020 [P] [US1] Endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/UploadCourseCoverEndpointTests.cs and RemoveCourseCoverEndpointTests.cs:
  - Upload: 202 `{ coverUploadStatus: "Scanning" }`; 400 for `EmptyFile`, `UnsupportedType` and `InvalidCrop`; 403; 404; 413 from `Content-Length`.
  - Remove: 204, 403, 404.
  - Per contracts/course-cover-api.md.
- [X] T021 [P] [US1] Frontend tests in frontend/education-platform-web/src/features/course-covers/:
  - `cover-placeholder.test.ts`: the same title gives the same initials and colour; one-word and empty titles work.
  - `components/CourseCover.test.tsx`: a URL shows the picture; null shows the placeholder; a load error falls back to the placeholder.
  - `components/CoverEditor.test.tsx`: a wrong type, over 5 MB, or under 640 × 360 is refused without upload; Save sends the file and the crop; Scanning shows "Checking picture…"; Rejected shows "This file was rejected" and Dismiss hides it; Remove asks first.

### Implementation for User Story 1

- [X] T022 [P] [US1] Add `ICourseCoverImageProcessor` (input: original stream, expected kind, crop area; output: card and banner WebP bytes or a rejection reason) in src/EducationPlatform.Application/Courses/Covers/Interfaces/ICourseCoverImageProcessor.cs (research R4)
- [X] T023 [P] [US1] Implement `SkiaCourseCoverImageProcessor` in src/EducationPlatform.Infrastructure/Images/SkiaCourseCoverImageProcessor.cs, following SkiaAvatarImageProcessor.cs:
  - Header check against data-model.md `CourseCoverRules.MaxPixels`.
  - Orientation, then the bounds check of the crop area.
  - High-quality resize to `CourseCoverRules.CardSize` and `CourseCoverRules.BannerSize`.
  - WebP quality 82.
  - Register it in CourseCoverServiceCollectionExtensions.cs.
  - Depends on T022.
- [X] T024 [US1] Share the magic-byte image type check. Move or wrap `AvatarImageType.Sniff` (src/EducationPlatform.Application/Profiles/Services/AvatarImageType.cs) so covers can use it, without changing avatar behaviour; avatar tests stay green.
- [X] T025 [US1] Add the `UploadCourseCover` use case in src/EducationPlatform.Application/Courses/Covers/UseCases/Commands/UploadCourseCover/ (Command with file name, stream, length and crop; Handler; Validator; Result with `CoverUploadStatus`; Error `{ NotFound, Forbidden, EmptyFile, UnsupportedType, InvalidCrop }`):
  - Access: owner or Admin.
  - It stores the original, calls `course.StartCoverUpload`, deletes a replaced pending original, enqueues `ProcessCourseCoverJob`, and saves.
  - The validator enforces data-model.md `CourseCoverRules.MaxBytes` and builds the `CoverCropArea`.
  - On `ConcurrencyConflictException` it discards changes, re-reads the course and retries once, reusing the stored original (research R7, T013's pattern).
  - Depends on T007, T010, T011 and T024.
- [X] T026 [US1] Add the `RemoveCourseCover` use case in src/EducationPlatform.Application/Courses/Covers/UseCases/Commands/RemoveCourseCover/ (Error `{ NotFound, Forbidden }`). It calls `course.RemoveCover` and enqueues the delete of the removed cover's folder and of any pending original (research R9). On `ConcurrencyConflictException` it re-reads and retries once (research R7). Depends on T007.
- [X] T027 [US1] Add `DeleteStoredFolderJob(prefix)` and its handler (`IFileStorage.DeleteByPrefixAsync`) next to DeleteStoredFileJob.cs in src/EducationPlatform.Application/Courses/Materials/Jobs/, or in src/EducationPlatform.Application/Common/Jobs/ if that fits better (research R9), with a handler test.
- [X] T028 [US1] Add `ProcessCourseCoverJob(CourseId, UploadId)` and its handler in src/EducationPlatform.Application/Courses/Covers/Jobs/ (research R1, mirroring ProcessAvatarUploadJobHandler.cs):
  - Scan, sniff and process.
  - Store both sizes under `StorageKeys.CourseCover`.
  - `CompleteCoverUpload` and save; then delete the original and enqueue `DeleteStoredFolderJob` for the previous cover.
  - Reject on any refusal.
  - Catch `ConcurrencyConflictException` as the avatar job does.
  - Depends on T022, T025 and T027.
- [X] T029 [US1] Add `RescanPendingCourseCoversJob` (recurring) and a repository method `GetStalePendingCoverUploadsAsync(olderThan)` on src/EducationPlatform.Application/Courses/Interfaces/ICourseRepository.cs, implemented in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs:
  - It re-enqueues uploads Scanning for longer than data-model.md `CourseCoverOptions.PendingRescanAfterMinutes`.
  - Register it as `RescanPendingAvatarsJob` is registered.
  - Add a test.
  - Depends on T028.
- [X] T030 [US1] When a Draft course is deleted, enqueue `DeleteStoredFolderJob(StorageKeys.CourseCoversPrefix(id))` after the save in src/EducationPlatform.Application/Courses/UseCases/Commands/DeleteCourse/DeleteCourseCommandHandler.cs, and extend its tests (FR-007). Depends on T027.
- [X] T031 [US1] Add the API DTOs in src/EducationPlatform.Api/Endpoints/Courses/DTO/: `UploadCourseCoverRequest` (file, cropX, cropY, cropWidth, cropHeight), `UploadCourseCoverResponse` and `RemoveCourseCoverRequest`.
- [X] T032 [US1] Add `UploadCourseCoverEndpoint` (`PUT /api/courses/{id:guid}/cover`, `TeacherOrAdmin`, `AllowFileUploads`, 5 MB + 64 KB limit with the 413 filter as in UploadMyAvatarEndpoint.cs) and `RemoveCourseCoverEndpoint` (`DELETE /api/courses/{id:guid}/cover`) in src/EducationPlatform.Api/Endpoints/Courses/. Map every error per contracts/course-cover-api.md. Depends on T025, T026 and T031.
- [X] T033 [US1] Extend `GetCourseById`: add the cover fields to the result in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourseById/, and add `coverUrl`, `coverBannerUrl` and `coverUploadStatus` (owner and Admins only) to src/EducationPlatform.Api/Endpoints/Courses/DTO/GetCourseByIdResponse.cs through `CourseCoverUrls`. Extend the existing GetCourseById handler and endpoint tests. Depends on T012.
- [X] T034 [P] [US1] Add the frontend types and API in frontend/education-platform-web/src/features/course-covers/types.ts and api/course-covers-api.ts: `upload(courseId, file, crop, onProgress)` through `apiClient`'s upload helper, `remove(courseId)`, and `resolveCoverUrl(url)`, which prefixes relative paths with `apiBaseUrl`. Add `coverUrl`, `coverBannerUrl` and `coverUploadStatus` to the course type in frontend/education-platform-web/src/features/courses/types.ts.
- [X] T035 [P] [US1] Add frontend/education-platform-web/src/features/course-covers/cover-placeholder.ts (initials and one of 8 colours by a stable title hash, with AA contrast), components/CoverPlaceholder.tsx and components/CourseCover.tsx (a 16:9 box, lazy loading, empty alt, falls back on error), per contracts/ui.md.
- [X] T036 [US1] Add frontend/education-platform-web/src/features/course-covers/hooks/use-course-cover-upload.ts:
  - Upload and remove mutations that invalidate the course and course list queries.
  - In frontend/education-platform-web/src/features/courses/hooks/use-courses.ts (`useCourse`), poll every 3 s while `coverUploadStatus` is Scanning, for at most 2 minutes, as `use-my-profile.ts` does.
  - Depends on T034.
- [X] T037 [US1] Add frontend/education-platform-web/src/features/course-covers/components/CoverEditor.tsx per contracts/ui.md "CoverEditor":
  - Choose (type, size and minimum-pixel checks before upload).
  - The framing dialog with `react-easy-crop` (`aspect={16 / 9}`, the zoom slider clamped so the area stays ≥ 640 × 360, arrow keys, and a card preview).
  - Save with progress, Checking, Rejected (with Dismiss for the current page view; data-model.md
    `Course.CoverUploadStatus` keeps `Rejected` until the next upload or remove), and Remove with
    confirmation.
  - Depends on T002, T035 and T036.
- [X] T038 [US1] Show the banner and the editor on the course page:
  - A `CourseCover` banner at the top of frontend/education-platform-web/src/pages/CoursePage.tsx.
  - `CoverEditor` for the owner and Admins in frontend/education-platform-web/src/features/courses/components/CourseDetailsTab.tsx.
  - The create form (CourseForm.tsx on CreateCoursePage) stays without a cover (FR-014).
  - Depends on T037.
- [X] T039 [P] [US1] Add the `courseCover.*` keys from contracts/ui.md "Translations" to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (2-space JSON, CRLF)

**Checkpoint**: US1 works on its own: quickstart S1 passes on the course page.

---

## Phase 4: User Story 2 - Users see cover images when browsing courses (Priority: P1)

**Goal**: Every course card and details page shows the cover or the placeholder. Published covers are
public and cacheable, and the others use signed links (FR-008–FR-012).

**Independent Test**: quickstart S2. Signed out, catalog cards show covers and placeholders in the same
shape. "My courses" and the Admin list show them too. A replaced cover shows at once, and the old public
URL is 404.

### Tests for User Story 2

- [X] T040 [P] [US2] Query tests in tests/EducationPlatform.UnitTests/Application/Courses/Covers/GetPublicCourseCoverQueryHandlerTests.cs:
  - A Published course with the matching current cover returns a stream.
  - An unknown course, Draft or Archived, an old `coverId`, or a bad size → `NotFound`.
- [X] T041 [P] [US2] Endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/GetPublicCourseCoverEndpointTests.cs:
  - 200 `image/webp` with `Cache-Control: public, max-age=86400, immutable` (data-model.md `CourseCoverOptions.PublicCacheSeconds`) and the `ETag`.
  - 404 with `no-store`.
- [X] T042 [P] [US2] Extend the catalog and course list tests (the GetCatalogCourses, GetCatalogCourse and GetCourses handler and endpoint tests under tests/EducationPlatform.UnitTests/):
  - `coverUrl` (and `coverBannerUrl` on details) are the public path for Published courses, a signed URL for Draft and Archived courses in the teacher's or Admin's list, and null without a cover.
- [X] T043 [P] [US2] Frontend tests:
  - frontend/education-platform-web/src/features/catalog/components/CatalogCourseCard.test.tsx and frontend/education-platform-web/src/features/courses/components/CourseCard.test.tsx: the cover renders above the title, and the placeholder renders without one.
  - Extend the catalog page test, if one exists, for the banner.

### Implementation for User Story 2

- [X] T044 [US2] Add the `GetPublicCourseCover` query in src/EducationPlatform.Application/Courses/Covers/UseCases/Queries/GetPublicCourseCover/ (CourseId, CoverId, Size; Error `{ NotFound }`), and a read method on `ICourseRepository` returning (Status, CoverId) for a course, implemented in CourseRepository.cs. Depends on T010.
- [X] T045 [US2] Add the `CourseCoverPerIp` rate-limit policy (600 per minute per IP, fixed window, as CatalogRateLimiting.cs) in src/EducationPlatform.Api/Services/CourseCoverRateLimiting.cs, and register it where the catalog policy is registered.
- [X] T046 [US2] Add `GetPublicCourseCoverEndpoint` (`GET /api/public/course-covers/{courseId:guid}/{coverId:guid}/{size}`, `AllowAnonymous`, the `CourseCoverPerIp` rate limit) in src/EducationPlatform.Api/Endpoints/Courses/GetPublicCourseCoverEndpoint.cs:
  - It streams the WebP with the cache headers from contracts/course-cover-api.md, and sends 404 with `no-store` otherwise.
  - Depends on T044 and T045.
- [X] T047 [US2] Add the cover to the catalog:
  - Add `CoverId` to `CatalogCourseRow`, `CatalogCourseSummary` and `CatalogCourseDetails` in src/EducationPlatform.Application/Catalog/DTO/, and select it in the `ICatalogReadRepository` implementation.
  - Add `coverUrl` to src/EducationPlatform.Api/Endpoints/Catalog/DTO/CatalogCourseItemResponse.cs, and `coverUrl` and `coverBannerUrl` to CatalogCourseDetailsResponse.cs, through `CourseCoverUrls` (always Published, so always the public path).
  - Depends on T012.
- [X] T048 [US2] Add the cover to the course list:
  - Add `CoverId` to src/EducationPlatform.Application/Courses/Models/CourseListItem.cs and select it in `CourseRepository.GetPageAsync`.
  - Add `coverUrl` to src/EducationPlatform.Api/Endpoints/Courses/DTO/CourseListItemResponse.cs through `CourseCoverUrls` (the course's status picks public or signed).
  - Depends on T012.
- [X] T049 [P] [US2] Add `coverUrl` (and `coverBannerUrl` on details) to frontend/education-platform-web/src/features/catalog/types.ts, and `coverUrl` to the course list item in frontend/education-platform-web/src/features/courses/types.ts
- [X] T050 [US2] Put `CourseCover` (card size) edge to edge at the top of frontend/education-platform-web/src/features/catalog/components/CatalogCourseCard.tsx and frontend/education-platform-web/src/features/courses/components/CourseCard.tsx, keeping the title link as the card's accessible name. Depends on T035 and T049.
- [X] T051 [US2] Show the banner on frontend/education-platform-web/src/pages/CatalogCoursePage.tsx (`coverBannerUrl`, placeholder otherwise). Depends on T035 and T049.

**Checkpoint**: US1 and US2 work: covers show in every list and details page (quickstart S1, S2).

---

## Phase 5: User Story 3 - Admin manages any course's cover (Priority: P2)

**Goal**: Admins set, replace and remove any course's cover; students can't (FR-002).

**Independent Test**: quickstart S3. As the Admin, remove another teacher's cover: the catalog shows the
placeholder. T2 and S1 get 403.

### Tests for User Story 3

- [X] T052 [P] [US3] Add Admin cases to UploadCourseCoverCommandHandlerTests.cs and RemoveCourseCoverCommandHandlerTests.cs: an Admin on another teacher's Draft, Published and Archived course succeeds. Add an Admin-and-Student case to the frontend course page test (the editor shows for the Admin and not for a student).

### Implementation for User Story 3

- [X] T053 [US3] Make sure the editor shows for Admins on any course and is hidden for students and other teachers, in frontend/education-platform-web/src/features/courses/components/CourseDetailsTab.tsx. Reuse the existing manage-course permission (`useCourseViewer`, `course-actions.ts`), not a new check.

**Checkpoint**: All three stories work.

---

## Phase 6: Polish & Quality Gates

- [X] T054 [P] Check that every new `courseCover.*` key exists in en, ro and ru with no untranslated text (FR-013, SC-006), in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json
- [X] T055 Run `dotnet format EducationPlatform.slnx --verify-no-changes`, `dotnet build EducationPlatform.slnx`, and the unit and architecture tests
- [X] T056 [P] Run `npm run lint`, `npm run build` and `npm test` in frontend/education-platform-web
- [ ] T057 Run specs/019-course-cover-image/quickstart.md S1–S4 against the running API and web app, and record the results in the Notes section of specs/019-course-cover-image/tasks.md. Include SC-004 (20 covers in 3 s on Fast 4G) and the EXIF and GPS check.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: depends on Setup; blocks every story.
- **US1 (Phase 3)**: depends on Foundational. It is the MVP.
- **US2 (Phase 4)**: depends on Foundational. It shows placeholders on its own, but needs US1 to have
  real covers to show. T050 and T051 reuse US1's `CourseCover` (T035).
- **US3 (Phase 5)**: depends on US1 (the same use cases and editor).
- **Polish (Phase 6)**: after the stories you ship.

### Within Each Story

- Tests first; they should fail before the implementation.
- Domain → use cases → jobs → endpoints → frontend API and hooks → components → pages.
- Backend contract changes (T032, T033, T046–T048) land before the frontend relies on real responses
  (AGENTS.md: Backend owns the API contract).

### Parallel Opportunities

- Foundational: T003, T004, T005, T006, T010, T011 and T014 together.
- US1: tests T015–T021 together; then T022, T023, T034, T035 and T039 together.
- US2: tests T040–T043 together; T045 and T049 alongside the backend work.
- Backend (src/, tests/) and frontend (frontend/) tasks of one story can run at the same time; the
  contract files are the hand-off.

---

## Parallel Example: User Story 1

```text
Tests:    T015 validator | T016 upload handler | T017 remove handler | T018 job | T019 Skia | T020 endpoints | T021 frontend
Then:     T022 processor interface | T023 Skia processor | T034 frontend API/types | T035 CourseCover + placeholder | T039 i18n
Then:     T024 → T025 → T026 → T027 → T028 → T029 → T030 → T031 → T032 → T033   and   T036 → T037 → T038
```

## Parallel Example: User Story 2

```text
Tests:    T040 query | T041 public endpoint | T042 list fields | T043 cards
Backend:  T044 → T045 → T046   and   T047 | T048
Frontend: T049 → T050 | T051
```

---

## Implementation Strategy

### MVP First (US1)

1. Phases 1 and 2.
2. Phase 3 (US1): teachers can set covers, and the course page shows them.
3. **Stop and validate** with quickstart S1.

### Incremental Delivery

1. Foundation → US1 (covers on the course page) → validate.
2. US2 (covers in every list and the public route) → validate with S2. This is the change users asked for.
3. US3 (Admin moderation) → validate with S3.
4. Polish and gates.

---

## Notes

- Ownership (AGENTS.md):
  - Backend tasks: `src/`, `tests/`.
  - Frontend tasks: `frontend/education-platform-web/`.
  - The migration (T009) is Backend-only.
  - No Platform change is needed: covers use the existing bucket, and the public route is in the API.
- Line endings: CRLF for `.cs`, spec docs and translation JSON; LF for frontend TS/TSX.
- `.specify/feature.json` stays at 002; pass `019` to later spec-kit commands.
- Implementation (2026-12-07):
  - Baseline (T001): build OK, 2,116 unit tests, frontend 52 files and 431 tests. After 019: 2,256 unit tests and 26 architecture tests pass, format is clean; frontend lint is clean, build OK, 58 files and 457 tests pass.
  - react-easy-crop 6.2.5 (T002): it moves the image with the arrow keys when the crop area has focus, so research R2's arrow-key fallback isn't needed. The zoom slider gives a keyboard zoom.
  - T024: the retry tests for the six course handlers are in one file, tests/EducationPlatform.UnitTests/Application/Courses/CourseCommandConcurrencyRetryTests.cs, rather than in each handler's tests file.
  - The upload command carries no file name: the type comes from sniffing the bytes.
  - The GetCourseById query is unchanged. The cover fields are on the Course entity, and the endpoint builds the URLs and shows the upload status only to the owner and Admins.
  - `DeleteStoredFolderJob` is in src/EducationPlatform.Application/Courses/Materials/Jobs/, next to `DeleteStoredFileJob`.
  - No catalog page test existed, so T043's banner case is covered by pages/CoursePage.test.tsx and CourseCover.test.tsx.
  - T057 (manual quickstart S1–S4, SC-004, EXIF and GPS check) is not run yet.
