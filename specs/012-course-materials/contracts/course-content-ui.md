# Contract: Course Materials and FAQ UI

**Feature**: [../spec.md](../spec.md) | **Research**: [../research.md](../research.md) (R13) |
**APIs**: [materials-api.md](./materials-api.md), [faq-api.md](./faq-api.md)

Frontend owns this contract. Code goes in `features/materials/` and `features/faq/`; every request goes
through `lib/api-client.ts` (uploads through its new `upload()` function).

## Where it appears

| Page | Who | Placement |
|------|-----|-----------|
| Course management (007, `CourseManagementView`) | Owner, Admin | Tabs `materials` and `faq` after `students`, selected by `?tab=materials` / `?tab=faq` |
| Student course view (`CourseStudentView`) | Active-enrollment students | Sections "Materials" and "FAQ" below the sessions; `?tab=materials` / `?tab=faq` scroll to them |

Notification links: `MaterialAdded` and `MaterialRejected` → `?tab=materials`; `FaqUpdated` → `?tab=faq`.

## Materials, staff

1. **Usage bar** at the top: "120 MB of 1 GB used", with `role="progressbar"` and its values.
2. **Drop zone**: a button-like area (Enter/Space opens the picker) that accepts several files. Text
   states the allowed types, "up to 25 MB each" and the remaining space. Disabled with an explanation on
   Archived courses.
3. **Client checks** before sending: extension on the allowed list and size ≤ 25 MB. A failing file gets
   its row with the error at once and is never sent.
4. **Upload queue**: one row per file with name, size, a labelled progress bar and Cancel. At most two
   upload at a time. Each row shows its own error:

   | Server answer | Message key |
   |---------------|-------------|
   | 400 `TooLarge` / 413 | `materials.errors.tooLarge` |
   | 400 `ExtensionNotAllowed` | `materials.errors.type` |
   | 400 `ContentMismatch`, `EmptyFile` | `materials.errors.content` |
   | 409 `QuotaExceeded` | `materials.errors.quota` (with the remaining space, formatted) |
   | 409 `CourseArchived` | `materials.errors.archived` |
   | network failure | `materials.errors.network` |

   A finished row disappears once the list shows the new material.
5. **List**: newest first. Each row has a file-type icon, title (or file name), file name under it when
   a title is set, size, upload date, a status badge and actions:
   - `Pending`: "Scanning" badge, no Download.
   - `Clean`: Download.
   - `Infected`: "Rejected: a threat was found in this file. It was deleted." No Download.
   - Delete on every row, with a confirmation dialog.
6. **Polling**: while any material is `Pending`, the list refetches every 5 seconds; it stops when none
   is.
7. **Empty**: "No materials yet" plus the drop zone.

## Materials, students

Read-only list of `Clean` materials (same row layout, no status or Delete). Empty: "No materials yet".

## Download

The Download button calls the download endpoint, then navigates a hidden link to the signed URL. The
button shows a spinner while waiting; an error shows a toast with Retry.

## FAQ, readers

A list of `<details>` elements; the summary is the question, the body is the answer rendered by
`MarkdownContent`. Empty: "No questions yet".

## FAQ, staff

- "Add question" opens a form: question (input, 300 max, counter) and answer (the existing Markdown
  editor, 4000 max, counter). Client checks mirror the server's.
- Each entry has Edit, Delete (with confirmation), "Move up" and "Move down". The first entry has no
  "Move up", the last no "Move down". A move sends the full new order and updates the list optimistically;
  on error it rolls back and shows a toast.
- Archived course: all change actions hidden, with the existing "This course is archived" notice.
- 409 `FaqLimitReached`: the add button is disabled at 100 entries with a hint.

## States, all sections

| State | Display |
|-------|---------|
| Loading | Skeleton rows |
| Error | Alert "We couldn't load the materials." / "…the questions." with "Try again" (`common.retry`) |
| 404 | The page's existing "Course not found" view |

## Accessibility

- Tabs follow 007's tab pattern.
- Drop zone: `role="button"`, `tabIndex=0`, an accessible name that includes the limits.
- Progress bars: `role="progressbar"`, `aria-valuenow`, labelled with the file name.
- Status badges are text, not color alone. Move buttons have labels naming the question.
- File names and titles are rendered as text, never as HTML.

## Translations

`materials.*` and `faq.*` keys in `en`, `ro` and `ru`. Sizes use `Intl.NumberFormat` in the current
language (KB, MB, GB).
