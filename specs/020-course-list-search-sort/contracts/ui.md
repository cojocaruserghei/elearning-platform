# Contract: Course list search and sort UI (020)

## Courses page (`/courses`)

**Filter bar** (`CourseFilters`), shown to every signed-in role:

| Control | Who | Behaviour |
|---------|-----|-----------|
| Search box (`type="search"`) | Everyone | Label `courses.filters.search` ("Search", existing); placeholder `courses.filters.searchPlaceholder`, whose existing text changes from "Search by title" to "Search by title or teacher"; max 200 characters; applied 300 ms after the last keystroke |
| Order select | Everyone | Label `courses.sort.label` ("Order"); options `courses.sort.newest` ("Newest first", default) and `courses.sort.oldest` ("Oldest first") |
| Status select, teacher combobox | Admins only | Unchanged (016) |

**Behaviour**:

- Changing the search or the order removes `page` from the address. The default order is not written.
- While a new page loads, the current list stays visible and dimmed.

**States**:

- **No courses at all**: the existing empty state.
- **No match**: the existing 016 state, `courses.noMatches` ("No course matches these filters") with the
  `courses.clearFilters` ("Clear filters") button, now shown to every role. Clear resets the search,
  status and teacher; the order stays.
- **Error**: the existing error message with Retry.

## Catalog page (`/catalog`)

**Filter bar** (`CatalogFilters`):

| Control | Behaviour |
|---------|-----------|
| Search box | Label `catalog.filters.search`; placeholder `catalog.filters.searchPlaceholder` ("Search by title or teacher"); max 200; 300 ms wait |
| Order select | Label `catalog.sort.label`; options `catalog.sort.next` ("Next session", default), `catalog.sort.newest`, `catalog.sort.oldest` |

**Order note**: the note under the heading follows the chosen order:

- `catalog.sortNote` (today's text) for Next session
- `catalog.sortNoteNewest` ("Newest courses first")
- `catalog.sortNoteOldest` ("Oldest courses first")

**States**:

- **No Published courses**: the existing `catalog.empty`.
- **No match**: `catalog.filters.noMatchTitle` with a `catalog.filters.clear` button.
- **Request limit**: the existing 429 message in `CatalogRequestError`.

**Admins**: signed-in Admins are still sent to `/courses` (016 FR-007).

## Accessibility

- Both controls have visible labels tied to the input.
- The search box clears with Escape (native `type="search"`).
- The order is a native `<select>`.
- The results count above each list (`catalog.totalCourses`, and the Courses page count) is in a
  `role="status"` region, so screen readers announce new results.

## Translation keys (en, ro, ru)

Changed text: `courses.filters.searchPlaceholder`. Reused as is: `courses.filters.search`,
`courses.noMatches`, `courses.clearFilters`, `catalog.sortNote`.

New keys: `courses.sort.{label,newest,oldest}`,
`catalog.filters.{search,searchPlaceholder,noMatchTitle,clear}`, `catalog.sort.{label,next,newest,oldest}`,
`catalog.sortNoteNewest`, `catalog.sortNoteOldest`.
