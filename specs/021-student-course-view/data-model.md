# Data Model: Enrolled Student Course View (021)

No stored data is added or changed, and no migration is needed. The page reads existing data through the
queries the student view already uses, and derives a few values from it.

## Read models (existing, unchanged)

| Source query | Type (frontend) | Fields used |
|--------------|-----------------|-------------|
| `useCourse(id)` | `Course` | `id`, `title`, `description`, `status`, `coverUrl` |
| `useMyCourseEnrollment(id)` | enrollment | `status` (only `Active` shows the new view) |
| `useCourseSessions(id)` | `CourseSession[]` | `id`, `title`, `startsAt`, `endsAt`, `status`, `classroomId`, `hasChat` |
| `useMaterials(id)` | `MaterialsResponse` | `materials[]`: `id`, `title`, `fileName`, `sizeBytes`, `uploadedAt` |
| `useCourseRecordings(id)` | `CourseRecordingsResponse` | `recordings[]`: `id`, `sessionTitle`, `status`, `startedAt`, `durationSeconds` |
| `useFaq(id)` | FAQ response | `items[]` (count only; the list is drawn by `FaqAccordion`) |

## Derived values (new, `features/courses/enrolled-course.ts`)

All are pure functions of the read models above.

### `EnrolledCourseTab`

`'overview' | 'materials' | 'recordings' | 'faq'`

- `parseEnrolledCourseTab(value: string | null)`: `materials`, `recordings`, `faq` map to themselves;
  `sessions`, `overview`, `null` and anything else map to `overview` (research R3).
- `overview` is never written to the address.

### `upNextSession(sessions) → CourseSession | null`

1. Live sessions, earliest `startsAt` first.
2. Otherwise Scheduled sessions, earliest `startsAt` first.
3. Otherwise `null`.

Completed and Cancelled sessions are never returned (research R4).

### `CourseCounts`

| Field | Rule |
|-------|------|
| `sessions` | all sessions listed in Overview |
| `materials` | `materials.length` (the API already returns Clean materials only to students) |
| `readyRecordings` | recordings with `status === 'Ready'` (header) |
| `recordings` | `recordings.length` (Recordings tab) |
| `faq` | `items.length` |

A count whose query has not loaded is `null` and is not shown; a failed query hides only its own count.

### `QuickAccess`

| Field | Rule |
|-------|------|
| `latestRecording` | the `Ready` recording with the latest `startedAt`, or `null` |
| `latestMaterial` | the material with the latest `uploadedAt`, or `null` |
| `materialType` | the file name's extension in capitals (`DOCX`); empty when there is none |

The Quick access card is hidden when both entries are `null` (FR-014).
