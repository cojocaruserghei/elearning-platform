# Feature Specification: Course List Search and Sort

**Feature Branch**: `020-course-list-search-sort`

**Created**: 2026-12-07

**Status**: Draft

**Input**: User description: "Course list pages should allow to search by teacher or title and sorting by create date"

The platform has two course list pages:

- **Courses** (`/courses`), for signed-in users. Admins see every course; Teachers see the courses they
  own; Students see the Published courses and the ones they are enrolled in. Today only Admins get a search
  box, and it matches the course title only (016 FR-004a). Admins also get a status filter and a teacher
  filter. The list is always ordered newest first.
- **Catalog** (`/catalog`), the public list of Published courses. It has no search and is ordered by the
  soonest upcoming session (006 FR-004).

This feature gives both pages one search box that matches the course title or the teacher's name, and a
choice of order by the date the course was created.

## Clarifications

### Session 2026-12-07

- Q: Should search ignore accents, so "Stefan" also finds "Ștefan"? → A: Yes. Matching ignores both letter
  case and accents (diacritics), in titles and teacher names (FR-003).
- Q: What order should the public Catalog show by default? → A: Next session, as today. Newest first and
  Oldest first are added as choices (FR-009).
- Q: Should the search also look inside the course description? → A: No. Only the title and the teacher's
  display name are searched (FR-003).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Search the Courses list by title or teacher (Priority: P1)

Any signed-in user on the Courses list types part of a course title or part of a teacher's name into one
search box. The list shows only the courses whose title or teacher's name contains that text. Admins keep
their status and teacher filters, and the search combines with them.

**Why this priority**: The Courses list is the page every signed-in user works from, and it grows as
courses are added. Finding a course by its title or by who teaches it is the main request.

**Independent Test**: Sign in as each role, type a title fragment and then a teacher-name fragment, and
check that only matching courses the user may already see are listed.

**Acceptance Scenarios**:

1. **Given** a Student on the Courses list, **When** they type "algebra", **Then** the list shows only the
   courses they can already see whose title contains "algebra" in any letter case.
2. **Given** an Admin on the Courses list, **When** they type "popescu", **Then** the list shows every
   course whose teacher's name contains "Popescu", together with the courses whose title contains it.
3. **Given** an Admin with the status filter set to Published, **When** they search, **Then** only
   Published courses that match the search are listed.
4. **Given** a search that matches nothing, **When** the list loads, **Then** it says that no course
   matches and offers a way to clear the search.
5. **Given** a user on page 3 of the list, **When** they change the search, **Then** the list returns to
   page 1.
6. **Given** a search in the page address, **When** the user reloads the page or opens a shared link,
   **Then** the same search is in the box and the same results are listed.

---

### User Story 2 - Sort the Courses list by creation date (Priority: P1)

Any signed-in user on the Courses list chooses whether courses are listed newest first or oldest first,
by the date each course was created. Newest first stays the default.

**Why this priority**: It was asked for together with search. Teachers and Admins look for a recent
course, or an old one to archive, and today they can only page through.

**Independent Test**: With three courses created on different days, switch between Newest first and Oldest
first and check the order and the paging.

**Acceptance Scenarios**:

1. **Given** the Courses list with no order chosen, **When** it loads, **Then** courses are listed newest
   first, as today.
2. **Given** the Courses list, **When** the user chooses Oldest first, **Then** the oldest course is first,
   the list returns to page 1, and paging continues in that order.
3. **Given** a search and Oldest first, **When** the list loads, **Then** only matching courses are listed,
   oldest first.
4. **Given** an order in the page address, **When** the user reloads or shares the link, **Then** the same
   order is chosen and shown.

---

### User Story 3 - Search and sort the public Catalog (Priority: P2)

A visitor, signed in or not, searches the Catalog by course title or teacher name with the same kind of
search box, and can list courses by their next session (the default, as today), newest first, or oldest
first.

**Why this priority**: The Catalog is where new students find courses, but it lists Published courses
only and is usually shorter than the Admin's list, so it follows the Courses list.

**Independent Test**: Signed out, search the Catalog for a teacher's name and switch the order; check
that only Published courses are listed and that the default order is unchanged.

**Acceptance Scenarios**:

1. **Given** a signed-out visitor on the Catalog, **When** they type part of a teacher's name, **Then**
   only Published courses whose title or teacher's name contains it are listed.
2. **Given** the Catalog with no order chosen, **When** it loads, **Then** it is ordered by the soonest
   upcoming session, as today.
3. **Given** the Catalog, **When** the visitor chooses Newest first, **Then** courses are listed by
   creation date, newest first, and the note about the order says so.
4. **Given** a search that matches nothing, **When** the Catalog loads, **Then** it says that no course
   matches and offers a way to clear the search.

---

### Edge Cases

- **Search with only spaces**: treated as no search; the full list is shown.
- **Letter case and accents**: matching ignores both. "stefan" finds "Ștefan", "sanatate" finds "Sănătate",
  and an accented search such as "Ștefan" also finds "Stefan".
- **Special characters**: characters such as `%`, `_` and `\` are matched literally, never as wildcards.
- **Long search text**: at most 200 characters, the limit the Admin's search has today. The search box
  takes no more than 200 characters, and a longer search in a page address is cut to its first 200. A
  request that sends more than 200 characters directly is refused as invalid input.
- **Teacher without a display name**: such a course can be found by its title only.
- **Teacher search on a Teacher's own list**: a Teacher sees only their own courses, so a match on the
  teacher's name lists all of them. This is expected and not an error.
- **Courses created at the same moment**: they keep a stable order between pages, so no course appears
  twice or is skipped when paging.
- **Unknown order in the address**: an order value the page does not know falls back to the default order.
- **Search changes while results are loading**: only the results for the latest search are shown.
- **Search reveals nothing extra**: the search never lists a course the user could not already see in the
  same list without searching.

## Requirements *(mandatory)*

### Functional Requirements

**Search**

- **FR-001**: The Courses list MUST show a search box to every signed-in user: Admin, Teacher and Student.
- **FR-002**: The Catalog MUST show a search box to every visitor, signed in or not.
- **FR-003**: A search MUST list a course when its title or its teacher's display name contains the
  search text, ignoring letter case, accents (diacritics such as ă, â, î, ș, ț, é, ё) and any spaces
  before or after the text.
- **FR-004**: On the Admin's Courses list, the search MUST replace today's title-only search (016 FR-004a)
  and MUST combine with the status and teacher filters, which stay as they are.
- **FR-005**: A search MUST only narrow the courses the user may already see in that list; it MUST NOT
  change who may see which course.
- **FR-006**: Search text MUST be limited to 200 characters. Characters in the text MUST be matched
  literally.
- **FR-007**: The list MUST update shortly after the user stops typing, without a separate search button,
  and MUST show only the results for the latest text.

**Order**

- **FR-008**: The Courses list MUST offer two orders: Newest first (the default) and Oldest first, both by
  the date the course was created.
- **FR-009**: The Catalog MUST offer three orders: Next session (the default, today's order), Newest first
  and Oldest first. The note under the Catalog's heading that explains the order MUST match the chosen
  order.
- **FR-010**: Every order MUST be stable across pages: courses created at the same moment MUST keep the
  same relative order on every page.

**Shared behaviour**

- **FR-011**: Changing the search or the order MUST return the list to its first page.
- **FR-012**: The search, the order and the page MUST be kept in the page address, so reloading, going
  back and opening a shared link show the same results. The default order MUST NOT be written to the
  address.
- **FR-013**: When a search matches no course, the list MUST say so and MUST offer a way to clear the
  search; this is distinct from the message shown when the list has no courses at all.
- **FR-014**: The total count shown above a list MUST count the matching courses only.
- **FR-015**: All new text (labels, order names, empty-result messages, the Catalog order note) MUST be
  available in English, Romanian and Russian.
- **FR-016**: The search box and the order control MUST be usable with the keyboard alone and MUST have
  labels that screen readers announce.

### Key Entities

- **Course** (existing): its title, its teacher and the date it was created are read; nothing is stored.
- **Teacher's display name** (existing, on the user profile): read for matching only.
- **List query** (not stored): the search text, the order and the page a user asks a list for.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Visitor (signed out) | Ownership rule |
|--------|-------|---------|---------|----------------------|----------------|
| Search and sort the Courses list | ✅ all courses | ✅ own courses only | ✅ Published and enrolled courses | ❌ | The list's existing visibility rules apply before the search |
| Search and sort the Catalog | ✅ (Admins are sent to the Courses list, as today: 016 FR-007) | ✅ | ✅ | ✅ | Published courses only |
| Status and teacher filters on the Courses list | ✅ | ❌ | ❌ | ❌ | Unchanged from 016 |

## API Surface *(include if the feature exposes or changes HTTP behavior)*

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| List courses with a search and an order | Signed-in users (as today) | A page of matching courses in the chosen order, with the matching total | Search too long or unknown order: refused as invalid input |
| List Catalog courses with a search and an order | Anyone (as today, within the Catalog's existing request limits) | A page of matching Published courses in the chosen order, with the matching total | Search too long or unknown order: refused as invalid input; too many requests: refused as today |

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**: Courses list (`/courses`) and Catalog (`/catalog`).
- **Who sees it**: Courses list: every signed-in role. Catalog: everyone; signed-in Admins are still sent
  to the Courses list.
- **Layout**: a search box and an order selector above the list. On the Admin's Courses list they join
  the existing filter bar; for Teachers and Students they appear on their own.
- **Empty / loading / error states**: while results load, the current list stays visible and dimmed, as
  today. No match: on the Courses list, the existing "No course matches these filters" message with Clear
  filters (now for every role); on the Catalog, a "No courses match your search" message with Clear
  search. Errors: the existing error message with Retry.
- **Localization**: search label and placeholder ("Search by title or teacher"), order label, the order
  names, the no-match message, the Clear action and the Catalog order notes, in en, ro and ru.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user finds a known course by part of its title or teacher's name in under 10 seconds, on a
  list of 500 courses.
- **SC-002**: Results appear within 1 second of the user stopping typing, for lists of up to 5,000 courses.
- **SC-003**: Paging through an ordered list of at least 100 courses shows every course exactly once, in
  every order.
- **SC-004**: In tests with each role, a search never lists a course the user could not see in the same
  list without searching (0 leaks).
- **SC-005**: A reloaded or shared link shows the same search, order and page in 100% of checks.
- **SC-006**: All new text is shown in the user's language in en, ro and ru, with no untranslated text.

## Assumptions

- **Both list pages are in scope.** "Course list pages" is read as the Courses list for every role and the
  public Catalog. Other lists that show courses (the dashboard, schedule and live classes) are out of scope.
- **Create date** means the date the course was created, which every course has. The date of publishing
  is not used.
- **One box, not two**: title and teacher are searched with one box, as asked ("search by teacher or
  title"). The Admin's separate teacher filter (choose one teacher from a list) stays, because it gives an
  exact match.
- **Matching is "contains", ignoring letter case and accents.** The course description is not searched.
- **Teacher name** means the teacher's display name shown on course cards. Email addresses are never
  searched, so a search cannot be used to look up who has which address.
- **No new data is stored**; no migration is needed beyond what the plan may choose for list speed.
- Paging sizes, the Admin's filters and the Catalog's request limits stay as they are.
