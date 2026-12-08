# Implementation Plan: Course Cover Image

**Branch**: `019-course-cover-image` (work continues on `develop`) | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/019-course-cover-image/spec.md`

## Summary

A course gets an optional 16:9 cover picture, shown at the top of every course card (catalog, "My
courses", Admin list) and as a banner on the course and catalog details pages. Courses without one show
the title's initials on a colour derived from the title.

How it works:

- **Upload** (research R1–R4):
  - The owner or an Admin picks a picture on the course page and frames it with a 16:9 crop frame
    (`react-easy-crop`).
  - The picture and the crop rectangle go to `PUT /api/courses/{id}/cover`, with the same pending-upload
    pattern as 014 avatars.
  - A background job scans the picture with ClamAV, then crops it with SkiaSharp to two WebP sizes,
    640 × 360 for cards and 1280 × 720 for the banner, and swaps them in.
- **Remove**: `DELETE /api/courses/{id}/cover`.
- **Serving** (research R5):
  - Published covers go through a new anonymous, cacheable API route,
    `GET /api/public/course-covers/{courseId}/{coverId}/{size}`. It checks on every request that the course
    is still Published and that the cover is still current, and is cached for at most 24 hours.
  - Draft and Archived covers use 1-hour signed storage links, as avatars do.
- **Course responses** (catalog list and details, course list, course details) gain cover URLs (research
  R6).
- **Data**: `Course` gains the cover fields, and an `xmin` concurrency token so that two cover uploads
  can't overwrite each other (research R7).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**:

- Backend: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql,
  Hangfire jobs (015), SkiaSharp (already used for avatars, 014), ClamAV through `IMalwareScanner` (012).
- Frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next.
- **New npm dependency**: `react-easy-crop` for the framing step (research R2; see Complexity Tracking).

**Storage**:

- PostgreSQL 17: new columns on `Courses` (migration `AddCourseCover`).
- The existing object storage (RustFS/S3 or Azure Blob, 012), under `courses/{courseId}/covers/`.

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`); Vitest + Testing Library in the frontend

**Target Platform**: Web API + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Domain (`Course`), Application, Infrastructure (persistence, image processing,
jobs), Api, Web

**Schema change**: Yes: migration `AddCourseCover`

**Performance Goals**:

- A catalog page of 20 covers loads within 3 seconds (SC-004). The card images are about 30–60 KB of
  WebP, and the browser loads them lazily.
- An accepted cover is visible within 1 minute of upload while ClamAV is running (SC-002).
- The public cover route answers from storage in under 200 ms; browsers and proxies cache it for up to
  24 hours.

**Constraints**:

- Covers are never shown before the scan passes (FR-004).
- A Published cover that stops being current stops being served within 24 hours (FR-011).
- Uploads are at most 5 MB; the request body is limited to 5 MB + 64 KB.

**Scale/Scope**: one cover per course. Up to a few thousand courses, and catalog pages of 20.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: image decoding stays in Infrastructure (`SkiaCourseCoverImageProcessor` behind an
  Application interface). Application builds URLs through `IFileStorage`, and the public route path is a
  constant, not an Api reference.
- [x] **II. Domain**: `Course` gets `StartCoverUpload`, `CompleteCoverUpload`, `RejectCoverUpload` and
  `RemoveCover` methods, plus a `CoverCropArea` value object that checks 16:9 and the minimum size. Time is
  passed in. Covers may change in every status, Archived included (research R8).
- [x] **III. Use cases**: `UploadCourseCover` and `RemoveCourseCover` commands, each with Command,
  Handler, Validator, Result and Error. `NotFound`, `Forbidden` and the file errors are returned, not
  thrown. `ICurrentUser` and `TimeProvider` are injected. The job handler follows
  `ProcessAvatarUploadJobHandler`.
- [x] **IV. Endpoints**:
  - `UploadCourseCoverEndpoint` and `RemoveCourseCoverEndpoint`, policy `TeacherOrAdmin`.
  - `GetPublicCourseCoverEndpoint` is anonymous with its own rate limit. It is the same exception the
    catalog (006) and unsubscribe (011) endpoints already make to the named-policy rule.
  - Every error is mapped to a status.
- [x] **V. Persistence**: `CourseConfiguration` maps the new columns and `xmin`; migration
  `AddCourseCover`. Repository methods sit behind `ICourseRepository`.
- [x] **VI. Tests**: domain, handler, validator, job, image processor and endpoint tests (research R10).
- [x] **VII. Frontend**:
  - `features/course-covers` holds the API, hooks and the `CourseCover`, `CoverPlaceholder` and
    `CoverEditor` components.
  - The card and page changes stay in their feature folders.
  - Uploads go through `api-client`'s upload helper. Keys are added in en, ro and ru.
- [x] **VIII. Realtime**: not touched.
- [x] **Quality gates**: format, build, unit and architecture tests, frontend lint, build and test.

Post-design re-check (after Phase 1): still all pass. The only addition is the new npm dependency, which
is justified below.

## Project Structure

### Documentation (this feature)

```text
specs/019-course-cover-image/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── course-cover-api.md
│   └── ui.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/Course.cs                                             # MODIFIED: cover fields and methods
│   ├── Enums/CourseCoverUploadStatus.cs                               # NEW: Scanning, Rejected
│   └── Entities/CoverCropArea.cs                                      # NEW: record, 16:9 and minimum size
├── EducationPlatform.Application/
│   ├── Common/Storage/StorageKeys.cs                                  # MODIFIED: cover keys
│   └── Courses/
│       ├── Covers/
│       │   ├── CourseCoverRules.cs                                    # NEW: sizes, limits, content type
│       │   ├── CourseCoverOptions.cs                                  # NEW: link minutes, rescan minutes
│       │   ├── CourseCoverUrls.cs                                     # NEW: public path or signed URL
│       │   ├── Interfaces/ICourseCoverImageProcessor.cs               # NEW
│       │   ├── Jobs/ProcessCourseCoverJob.cs + Handler                # NEW
│       │   ├── Jobs/RescanPendingCourseCoversJob.cs + Handler         # NEW
│       │   └── UseCases/
│       │       ├── Commands/UploadCourseCover/…                       # NEW
│       │       ├── Commands/RemoveCourseCover/…                       # NEW
│       │       └── Queries/GetPublicCourseCover/…                     # NEW
│       ├── Interfaces/ICourseRepository.cs                            # MODIFIED: pending-cover lookups
│       └── UseCases/Commands/DeleteCourse/DeleteCourseCommandHandler.cs   # MODIFIED: delete cover files
├── EducationPlatform.Infrastructure/
│   ├── Images/SkiaCourseCoverImageProcessor.cs                        # NEW
│   ├── Persistence/Configurations/CourseConfiguration.cs              # MODIFIED: columns, xmin
│   ├── Persistence/Repositories/CourseRepository.cs                   # MODIFIED
│   ├── Persistence/Migrations/<timestamp>_AddCourseCover.cs           # NEW
│   └── Courses/CourseCoverServiceCollectionExtensions.cs              # NEW: options, processor, recurring job
└── EducationPlatform.Api/
    ├── Endpoints/Courses/UploadCourseCoverEndpoint.cs                 # NEW
    ├── Endpoints/Courses/RemoveCourseCoverEndpoint.cs                 # NEW
    ├── Endpoints/Courses/GetPublicCourseCoverEndpoint.cs              # NEW
    ├── Endpoints/Courses/DTO/UploadCourseCoverRequest.cs, …Response.cs, CourseCoverResponse.cs   # NEW
    ├── Endpoints/Courses/DTO/CourseListItemResponse.cs, GetCourseByIdResponse.cs                 # MODIFIED
    ├── Endpoints/Catalog/DTO/CatalogCourseItemResponse.cs, CatalogCourseDetailsResponse.cs       # MODIFIED
    └── Services/CourseCoverRateLimiting.cs                            # NEW

tests/EducationPlatform.UnitTests/
├── Domain/Entities/CourseCoverTests.cs                                # NEW
├── Domain/Entities/CoverCropAreaTests.cs                            # NEW
├── Application/Courses/Covers/…HandlerTests.cs, …ValidatorTests.cs, ProcessCourseCoverJobHandlerTests.cs   # NEW
├── Infrastructure/Images/SkiaCourseCoverImageProcessorTests.cs        # NEW
└── Api/Endpoints/Courses/UploadCourseCoverEndpointTests.cs, RemoveCourseCoverEndpointTests.cs,
    GetPublicCourseCoverEndpointTests.cs                               # NEW

frontend/education-platform-web/src/
├── features/course-covers/
│   ├── api/course-covers-api.ts                                       # NEW: upload, remove
│   ├── hooks/use-course-cover-upload.ts                               # NEW
│   ├── components/CourseCover.tsx                                     # NEW: image or placeholder, 16:9, lazy
│   ├── components/CoverPlaceholder.tsx                                # NEW
│   ├── components/CoverEditor.tsx                                     # NEW: choose, frame, save, remove
│   ├── cover-placeholder.ts                                           # NEW: initials and colour from title
│   └── types.ts                                                       # NEW
├── features/catalog/components/CatalogCourseCard.tsx                  # MODIFIED: cover on top
├── features/courses/components/CourseCard.tsx                         # MODIFIED: cover on top
├── features/courses/components/CourseDetailsTab.tsx                   # MODIFIED: CoverEditor for managers
├── features/courses/hooks/use-course.ts (or equivalent)               # MODIFIED: poll while Scanning
├── pages/CatalogCoursePage.tsx, pages/CoursePage.tsx                  # MODIFIED: banner
├── features/{catalog,courses}/types.ts                                # MODIFIED: cover fields
└── i18n/locales/{en,ro,ru}/translation.json                           # MODIFIED: courseCover.*
```

**Structure Decision**: Covers are a course concern, so they live under `Application/Courses/Covers`,
next to `Courses/Materials` (012). The frontend gets its own `features/course-covers` folder because three
features use it: catalog, courses, and the course page.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| New npm dependency `react-easy-crop` | The clarified spec needs drag and zoom of a 16:9 frame with mouse, touch and keyboard (FR-005) | A hand-written cropper means pointer, pinch, wheel and keyboard handling plus bounds maths to build and test. The library is small and MIT-licensed, and handles all of these |
| Anonymous endpoint `GET /api/public/course-covers/…` without a named policy | Published covers must load for visitors and be cacheable (FR-011, clarification) | A public-read bucket prefix needs per-provider anonymous policies (S3, RustFS, Azure; Platform work), and would keep serving after unpublishing. Signed links change each response, so they can't be cached across page loads |
| `xmin` concurrency token on `Course` | A finishing cover job and a newer upload or remove could overwrite each other | A conditional SQL update would bypass the entity's methods (Principle II). `CourseSession` already uses `xmin`. Course commands gain a retry-once on conflict (research R7) |
