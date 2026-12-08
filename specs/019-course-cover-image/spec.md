# Feature Specification: Course Cover Image

**Feature Branch**: `019-course-cover-image`

**Created**: 2026-12-07

**Status**: Draft

**Input**: User description: "Course should have a cover image, so when a user browse the list of courses he can see image. Something like in attached view"

The attached view is a course card: a wide image across the top of the card, then the course title,
the teacher's name and other details below it. This feature adds the image. The card's other parts in
the attachment (price, "Add to cart", ratings, "Bestseller" and "Premium" badges, favourites) do not
exist on this platform and are out of scope.

## Clarifications

### Session 2026-12-07

- Q: How should a cover picture be fitted into the wide 16:9 card shape when its shape differs? → A: The
  teacher picks the area: before saving, they drag and zoom a 16:9 frame over the picture to choose the
  visible part. The frame starts centred and as large as fits.
- Q: Who can see the cover of a Published course? → A: Anyone: Published covers are public pictures that
  load fast and can be cached, like the catalog. Draft and Archived covers stay behind the usual course
  access.
- Q: What does a course without a cover show on its card? → A: The course title's initials on a colour
  derived from the title, in the same 16:9 area (FR-010).
- Q: Where can a teacher set a cover? → A: Only on an existing course's page; the create-course form does
  not take a cover (FR-014).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Teacher sets a cover image for their course (Priority: P1)

The teacher who owns a course uploads a picture as the course's cover image from the course page. They
can replace it with another picture or remove it at any time. Until a cover is set, the course shows a
generated placeholder.

**Why this priority**: Without a way to set the image there is nothing to show in the lists. It is the
smallest slice that delivers value: the teacher's own course page shows the cover at once.

**Independent Test**: As a teacher, open your course, upload a JPEG as its cover, and see it on the
course page; replace it with a PNG, then remove it and see the placeholder.

**Acceptance Scenarios**:

1. **Given** a course the teacher owns, **When** they choose a JPEG, PNG or WebP picture of at most 5 MB,
   **Then** they see it with a 16:9 frame, centred and as large as fits, and a preview of the card.
2. **Given** that frame, **When** the teacher drags and zooms it and saves, **Then** the picture is
   checked and, once accepted, shown as the course's cover with exactly the framed area.
3. **Given** a course with a cover, **When** the teacher uploads a new picture, **Then** the new picture
   replaces the old one once it is accepted; until then the old cover stays.
4. **Given** a course with a cover, **When** the teacher chooses "Remove cover", **Then** the placeholder
   is shown again.
5. **Given** a file that is not a JPEG, PNG or WebP picture, or is larger than 5 MB, **When** uploaded,
   **Then** it is refused with a message that says why, and the current cover stays.
6. **Given** a picture that fails the safety check, **When** the check finishes, **Then** it is rejected,
   the teacher sees "This file was rejected", and the current cover stays.
7. **Given** a course owned by another teacher, **When** a teacher tries to change its cover, **Then**
   they are refused.
8. **Given** a Draft, Published or Archived course, **Then** its owner can set, replace and remove the
   cover in any of these statuses.

---

### User Story 2 - Users see cover images when browsing courses (Priority: P1)

Anyone browsing courses sees each course's cover at the top of its card: visitors and students in the
public catalog, and teachers, students and Admins in "My courses" and the Admin course list. Courses
without a cover show a placeholder, so every card has the same shape.

**Why this priority**: This is what the user asked for: recognisable, attractive course lists.

**Independent Test**: Give one Published course a cover and leave another without one. Open the
catalog signed out, then "My courses" as a student enrolled in both: the first card shows its picture,
the second a placeholder, and both cards have the same height of image area.

**Acceptance Scenarios**:

1. **Given** a Published course with a cover, **When** anyone (signed in or not) opens the catalog,
   **Then** its card shows the cover across the top, above the title.
2. **Given** a course without a cover, **When** it appears in any course list, **Then** its card shows a
   placeholder made from the course title (its initials on a colour chosen from the title), in the same
   space and shape as a cover.
3. **Given** "My courses" (teacher or student) or the Admin course list, **Then** each card shows the
   cover or placeholder in the same way as the catalog.
4. **Given** a course's details page (catalog details and the course page), **Then** the cover is shown
   as a wide banner at the top.
5. **Given** a cover that cannot be loaded (network error or an expired link), **Then** the placeholder
   is shown instead of a broken image.
6. **Given** the cover was just replaced, **When** a user opens or refreshes a course list, **Then** they
   see the new cover, not the old one.

---

### User Story 3 - Admin manages any course's cover (Priority: P2)

An Admin can set, replace or remove the cover of any course, for example to remove an unsuitable
picture.

**Why this priority**: Moderation is needed but rare; teachers handle their own covers.

**Independent Test**: As an Admin, open another teacher's course, remove its cover, and see the
placeholder in the catalog.

**Acceptance Scenarios**:

1. **Given** any course, **When** an Admin uploads or removes its cover, **Then** the change applies as
   it does for the owner.
2. **Given** a student, **When** they try to change any course's cover, **Then** they are refused.

---

### Edge Cases

- **Very wide, tall or small pictures**: the frame keeps the 16:9 shape whatever the picture's shape; the
  teacher cannot zoom the frame below 640 × 360 pixels of the picture. Pictures smaller than 640 × 360
  are refused with a message giving the minimum size.
- **Keyboard and touch**: the frame can be moved and zoomed with the keyboard and by touch, not only with
  a mouse.
- **Changing the framing later**: needs choosing the picture again; the original is not kept.
- **Animated pictures** (animated WebP or PNG): only the first frame is kept.
- **Picture with location or camera data**: that data is removed when the picture is resized.
- **Two uploads in a row**: the last accepted upload wins; an upload still being checked is replaced by
  a newer one.
- **Upload while the check service is down**: the upload waits and is checked later; the current cover
  (or placeholder) stays until it is accepted.
- **Course deleted** (Draft courses can be deleted, 001): its cover pictures are deleted too.
- **Cover replaced or removed**: the old picture is deleted from storage; a cached public copy may be seen
  for up to 24 hours (FR-011).
- **Course archived**: its cover is no longer public; enrolled students and the owner still see it.
- **Course title changes**: the placeholder follows the new title.
- **Long lists**: covers load as they come into view, so the list is usable before every picture has
  loaded.
- **Accessibility**: the cover is decorative next to the course title (the title is the card's link
  text), so screen readers do not read it twice.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A course MUST be able to have at most one cover image.
- **FR-002**: The course's owner and Admins MUST be able to upload a cover, replace it and remove it, in
  any course status (Draft, Published, Archived). Other users MUST NOT.
- **FR-003**: An uploaded cover MUST be a JPEG, PNG or WebP picture, identified by its content (not only
  its name), of at most 5 MB and at least 640 × 360 pixels. Other files MUST be refused with a message
  saying why.
- **FR-004**: An uploaded cover MUST pass the same safety (malware) check as other uploads (012, 014)
  before anyone sees it. A rejected file MUST be discarded and the person who uploaded it told "This
  file was rejected".
- **FR-005**: Before saving, the uploader MUST choose the visible 16:9 area by moving and zooming a frame
  over the picture (starting centred and as large as fits), with a preview of how the card will look,
  usable by mouse, touch and keyboard. The accepted cover MUST be cropped to exactly that area and stored in a size suited to
  cards and a larger size suited to the details banner, with picture metadata removed.
- **FR-006**: Until a new upload is accepted, the previous cover (or the placeholder) MUST stay visible.
  The uploader MUST see that the new picture is being checked.
- **FR-007**: Replaced and removed covers, and the covers of deleted courses, MUST be deleted from
  storage.
- **FR-008**: Every course card in the public catalog, "My courses" (teacher and student) and the Admin
  course list MUST show the cover at the top of the card, above the title, in a 16:9 area.
- **FR-009**: The catalog details page and the course page MUST show the cover as a wide banner.
- **FR-010**: A course without a cover, or whose cover cannot be loaded, MUST show a placeholder in the
  same area: the initials of the course title on a colour derived from the title, so the same course
  always gets the same placeholder.
- **FR-011**: The cover of a Published course MUST be public: anyone, including visitors who are not
  signed in, can load it, and it MAY be cached. Covers of Draft and Archived courses MUST be visible only
  to users who can already see those courses, through links that expire. When a course leaves Published
  (archived, or a cover replaced or removed), its old public picture MUST stop being served within 24
  hours.
- **FR-012**: A changed cover MUST appear in lists the next time they are loaded; no stale picture is
  shown after a refresh. A new cover gets a new address, so caching of the old one (FR-011) never hides
  it.
- **FR-013**: All new text (upload, replace, remove, "Checking picture…", errors, placeholder
  description) MUST be translated into en, ro and ru.
- **FR-014**: The cover is set, replaced and removed only on an existing course's page. Creating a course
  MUST NOT ask for a cover; a new course starts with the placeholder.

### Key Entities

- **Course** (EXTENSION, 001): gains a cover image reference, a pending cover (the upload being checked)
  and the state of the latest upload (checking, rejected). No new course status.
- **Cover image** (stored file, not an entity): the card and banner sizes of an accepted picture, kept in
  the same file storage as materials and avatars (012, 014).

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Upload, replace or remove a course cover | ✅ any course | own only | ❌ | course.TeacherId == current user |
| See a Published course's cover | ✅ | ✅ | ✅ | Also visitors (public catalog, 006) |
| See a Draft or Archived course's cover | ✅ | own only | enrolled, where the course is already visible to them | Same rules as seeing the course |

## Business Rules & State Transitions

- **BR-001**: Cover upload state: none → checking → accepted (it becomes the cover) or rejected (the
  file is discarded). A new upload while one is checking replaces the one being checked.
- **BR-002**: Setting or removing a cover never changes the course status, and is allowed in every
  course status.
- **BR-003**: A course is valid without a cover; publishing does not require one.

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| Upload a course cover | Teacher (owner), Admin | Accepted for checking; the cover changes once it passes | Not found, Forbidden, Empty file, Wrong type, Too large, Too small |
| Remove a course cover | Teacher (owner), Admin | The course has no cover | Not found, Forbidden |
| Course lists and details (catalog, my courses, Admin list, course page) | As today | Each course includes its cover's address, or none | As today |

## Data & Migrations

- **New or changed data**: on Course: the cover file reference, the pending upload reference and the
  upload state.
- **Existing data**: existing courses have no cover and show the placeholder; no backfill.
- **Retention / deletion**: replaced, removed and rejected pictures are deleted; a deleted course's
  covers are deleted.

## Frontend Experience

- **Screens / routes affected**: `/catalog` and `/catalog/:id` (cards and banner); `/courses` ("My
  courses" for teachers and students, and the Admin course list, 016); the course page (banner, and the
  cover controls for the owner and Admins in the course details/edit area).
- **Who sees it**: covers: everyone who can see the course. Controls: the owner and Admins.
- **Empty / loading / error states**: placeholder when there is no cover or it fails to load; a quiet
  loading block while a cover loads; "Checking picture…" after an upload; inline errors for refused
  files; "This file was rejected" after a failed check.
- **Localization**: cover control labels, framing help ("Drag to move, zoom to resize"), file rules ("JPEG, PNG or WebP, up to 5 MB, at least
  640 × 360"), checking and error messages, in en / ro / ru.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A teacher can choose, frame and save a course cover in under 1 minute from opening the
  course page.
- **SC-002**: An accepted cover appears on the course's cards within 1 minute of upload when the safety
  check is running.
- **SC-003**: 100% of course cards in the catalog, "My courses" and the Admin course list show either the
  course's cover or a placeholder, and every card's image area has the same shape.
- **SC-004**: A catalog page of 20 courses shows readable titles at once and all its covers within 3
  seconds on a typical home broadband connection.
- **SC-005**: No file that fails the safety check, and no picture outside the allowed types and sizes,
  is ever shown to users.
- **SC-006**: Every new text is shown translated in en, ro and ru.

## Assumptions

- The owner teacher and Admins manage covers, as they edit other course details today (001, 016).
- Cover rules follow the avatar rules (014) where they fit: content-checked types, a safety scan,
  server-side resizing, the old picture kept until the new one passes, and short-lived links for
  private pictures. The limits differ: 5 MB and at least 640 × 360, cropped to the 16:9 area the uploader
  chooses.
- Re-framing an existing cover means choosing the picture again; only the cropped sizes are kept, not the
  original upload.
- The placeholder is generated on screen from the title; no default picture is stored.
- The rest of the attached card (price, cart, ratings, sales badges, favourites) is out of scope; the
  card keeps the information it has today (title, teacher, description excerpt, next session, status).
- All three course lists (catalog, "My courses", Admin course list) already use cards, so no table view
  needs a thumbnail.
- A course title and cover are already public once Published (006), so a public cover adds no new exposure.
