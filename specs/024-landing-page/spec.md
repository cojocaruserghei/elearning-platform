# Feature Specification: Landing Page

**Feature Branch**: `024-landing-page`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "System should have landing page. The goal of the landing page is to show what
courses we have, and lead to register and enroll in course"

**Depends on**:
- [006-public-course-catalog](../006-public-course-catalog/spec.md): the public list of Published courses, the
  course page and the "sign up, then enroll" flow the landing page leads into.
- [019-course-cover-image](../019-course-cover-image/spec.md): course cover pictures on the cards.
- [020-course-list-search-sort](../020-course-list-search-sort/spec.md): the catalog's search, which the landing
  page can hand a search to.
- [005-identity-users](../005-identity-users/spec.md) and [023-google-sign-in](../023-google-sign-in/spec.md):
  sign-up by password or Google.

## Clarifications

### Session 2026-12-08

- Q: Which courses appear on the landing page? → A: The 6 Published courses whose next session starts soonest,
  in the catalog's default order; courses with no planned session only fill the remaining places.
- Q: What do signed-in users see at the main address? → A: Their dashboard, as today. Only signed-out visitors
  get the landing page.
- Q: Who manages the landing page text? → A: Fixed text in English, Romanian and Russian, shipped with the
  platform. Changing it means a new release.
- Q: After someone signs up with the landing page's "Create a free account" button, where should they land?
  → A: On the full course catalog, so their first step is choosing a course (FR-007).
- Q: What should the landing page's main headline say? → A: "Live online courses with real teachers", translated
  into Romanian and Russian (FR-002).
- Q: Should the landing page also speak to people who want to teach? → A: No. The page is for students only;
  teacher recruitment is out of scope.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what the platform offers (Priority: P1)

A visitor who is not signed in opens the platform's main address. Instead of being sent to the sign-in form,
they see a landing page that says in one sentence what the platform is, shows a selection of open courses with
their teachers and start dates, and offers two clear next steps: create an account, or browse all courses.

**Why this priority**: Today a visitor's first screen is a sign-in form, which tells a newcomer nothing and
gives them no reason to sign up. This story alone makes the platform presentable to new people.

**Independent Test**: Signed out, open the main address. The landing page appears with the headline, up to
the agreed number of Published course cards and the "Create a free account" and "Browse all courses" actions.
No Draft or Archived course appears.

**Acceptance Scenarios**:

1. **Given** a signed-out visitor, **When** they open the main address, **Then** they see the landing page, not
   the sign-in form.
2. **Given** Published courses exist, **When** the landing page loads, **Then** it shows course cards
   for the 6 Published courses whose next session starts soonest (the catalog's default order), each with the cover picture (or the standard placeholder), title, short description,
   teacher's display name and next session date (or "No sessions planned yet").
3. **Given** Draft or Archived courses, **When** the landing page loads, **Then** they never appear.
4. **Given** more Published courses than the landing page shows, **Then** a "Browse all courses" action leads to
   the full catalog.
5. **Given** a visitor, **When** they read the page, **Then** it also explains in three short steps how the
   platform works (create an account, enroll in a course, join live classes and watch recordings).
6. **Given** a signed-out visitor, **When** they open any other page that needs an account, **Then** they are
   still sent to the sign-in page, as today.

---

### User Story 2 - Go from the landing page to an enrollment (Priority: P1)

A visitor finds a course on the landing page, opens it, creates an account and is enrolled, without searching
for the course again.

**Why this priority**: Turning visitors into enrolled students is the page's purpose. It reuses the catalog's
existing "sign up, then enroll" flow, so it adds little risk.

**Independent Test**: Signed out, open a course from the landing page, choose to enroll, create an account
(password or Google) and confirm you are back on that course's page, signed in, and can finish enrolling.

**Acceptance Scenarios**:

1. **Given** a course card, **When** the visitor selects it, **Then** they see that course's public page with its
   full description and schedule.
2. **Given** a signed-out visitor on that course page, **When** they choose to enroll, **Then** they are asked to
   sign up or sign in and afterwards come back to the same course to finish enrolling (as in 006).
3. **Given** a visitor who presses "Create a free account" on the landing page, **When** sign-up succeeds,
   **Then** they are signed in and land on the full catalog, so their next step is choosing a course.
4. **Given** a visitor who presses "Log in" on the landing page, **When** sign-in succeeds, **Then** they land on
   their dashboard, as after any sign-in.
5. **Given** a visitor who types a word in the landing page's course search, **When** they submit it, **Then**
   the full catalog opens with that search applied.

---

### User Story 3 - Signed-in users keep their workspace (Priority: P2)

People who already have an account are not slowed down by a marketing page.

**Why this priority**: The landing page is for newcomers; existing users must not lose their direct way into
the app.

**Independent Test**: Signed in as a Student, Teacher and Admin in turn, open the main address: each lands
where they land today. Signed out, the landing page appears.

**Acceptance Scenarios**:

1. **Given** a signed-in user (Student, Teacher or Admin), **When** they open the main address, **Then** they see
   their dashboard, as today; they never see the landing page while signed in.
2. **Given** a user who signs out, **When** sign-out finishes, **Then** they see the landing page.

### Edge Cases

- **No Published course yet**: the courses section shows "New courses are coming soon"; the headline, the
  explanation and the "Create a free account" action still work.
- **The course list cannot be loaded** (network error, rate limit): the rest of the page still shows, the
  courses section shows a short message with a "Try again" action and the "Browse all courses" link.
- **A course on the page is unpublished while the visitor reads it**: opening it shows the catalog's existing
  "This course isn't available" message.
- **Very long titles or descriptions**: titles wrap and descriptions are cut to a fixed number of lines, as on
  the catalog cards; nothing overflows the card.
- **Language**: a visitor can switch between English, Romanian and Russian on the landing page; the choice
  carries into sign-up as the new account's language (as on the sign-up page today).
- **Small screens**: the page works from a 360-pixel-wide phone screen up, with no sideways scrolling.
- **Invitation links** (008) keep landing on the catalog course page; they do not go through the landing page.
- **Local-network address** (`https://<LAN_IP>:8443`): the landing page works there too; only the Google option is
  hidden, as 023 decided.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The platform MUST show a public landing page to signed-out visitors at its main address, and the
  dashboard, as today, to signed-in users. Every
  other page that needs an account MUST keep sending signed-out visitors to the sign-in page, as today.
- **FR-002**: The landing page MUST state what the platform is, with the headline "Live online courses with real
  teachers" (translated in ro and ru), and offer two primary actions: "Create a free
  account" (sign-up) and "Browse all courses" (the full catalog). The header keeps the guest
  header's existing "Log in" and "Sign up" links (the same labels as on the catalog pages).
- **FR-003**: The landing page MUST show Published courses only, at most 6 cards: the first 6 of the public
  catalog in its default order (next session soonest first, courses with no planned session last, 006 FR-004). Each card MUST show the cover picture or placeholder, title, a short
  plain-text description, the teacher's display name and the next session date or "No sessions planned yet".
- **FR-004**: Selecting a course card MUST open that course's public catalog page, from which the existing
  006 enroll flow continues, including sign-up or sign-in and the return to the same course.
- **FR-005**: The landing page MUST explain how the platform works in three short steps.
- **FR-006**: The landing page MUST offer a course search that opens the full catalog with the search applied
  (020).
- **FR-007**: Sign-up started from the landing page's "Create a free account" MUST end with the new user on the
  full catalog; sign-in started from the landing page MUST end on the dashboard.
- **FR-008**: The landing page MUST show no data beyond what the public catalog already shows: no e-mail
  addresses, user ids, enrollment or student counts.
- **FR-009**: All landing page text MUST be fixed text shipped with the platform, in English, Romanian and
  Russian, with a language switch on the page. No one edits it inside the platform.
- **FR-010**: The landing page MUST have a page title and a short description per language, so that links to
  it shared in messages or found by search engines show what the platform is.
- **FR-011**: The landing page MUST stay usable when the course list fails to load (see Edge Cases).
- **FR-012**: The landing page MUST be usable with a keyboard alone and by screen readers, with a visible focus
  ring on every action.

### Key Entities *(include if feature involves data)*

- No new entities. The course cards are a read of the public catalog (006): **Course** (Published only), its
  next **CourseSession** and the teacher's display name.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Guest | Ownership rule |
|--------|-------|---------|---------|-------|----------------|
| See the landing page at the main address | ❌ (dashboard) | ❌ (dashboard) | ❌ (dashboard) | ✅ | Signed-out visitors only |
| See the course cards | ✅ | ✅ | ✅ | ✅ | Published courses only |
| Enroll from a card's course page | ❌ | ❌ | ✅ | ❌ (sign up or sign in first) | 002 and 006 rules apply |

## Business Rules & State Transitions

- **BR-001**: The landing page never changes data. Enrolling uses the existing 002 command through the 006
  course page.
- **BR-002**: A course appears on the landing page only while it is Published (006 BR-002).

## API Surface

No new operation: the course cards read the first page of the existing public catalog list (006, 020) in its
default order.

## Data & Migrations

- **New or changed data**: none. The landing page text ships with the platform's translations.
- **Existing data**: unchanged.
- **Retention / deletion**: N/A.

## Frontend Experience

- **Screens / routes affected**:
  - The main address (`/`): the landing page for signed-out visitors; the dashboard, unchanged, for signed-in
    users.
  - `/register` and `/login`: where each lands after success when started from the landing page (FR-007).
  - Sign-out: ends on the landing page.
- **Who sees it**: every signed-out visitor.
- **Sections, top to bottom**: a header (platform name, language switch, and the existing "Log in" and "Sign up" links); a
  headline with a one-sentence description, the two primary actions and the course search; the course cards
  with "Browse all courses"; the three "how it works" steps; a closing call to "Create a free account"; a
  footer.
- **Empty / loading / error states**: placeholder cards while loading; "New courses are coming soon" when none
  are Published; a short error message with "Try again" when the list fails.
- **Localization**: all text, the dates (browser local time with the time zone shown) and the page title and
  description in en, ro and ru.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A first-time visitor can go from the landing page to an Active enrollment in a course they saw
  there, including creating an account, in under 3 minutes and without typing the course's name or address.
- **SC-002**: The landing page, including its course cards, is readable within 2 seconds of opening it on a
  typical home broadband connection.
- **SC-003**: 100% of the courses shown are Published, and no page content includes an e-mail address, a user
  id or a student count (checked by tests).
- **SC-004**: In usability checks, at least 9 of 10 first-time visitors can say what the platform offers and
  find the sign-up action within 10 seconds of opening the page.
- **SC-005**: An automated accessibility check of the landing page reports no failed checks, in all three
  languages, on phone and desktop widths.
- **SC-006**: Signed-in users reach their workspace from the main address with no more steps than today.

## Assumptions

- The landing page is a page of the existing web app, not a separate website.
- The course cards reuse the catalog's card design so a course looks the same on both pages.
- No testimonials, prices, statistics or teacher profiles appear for now; the platform has no data for them
  and student counts are kept private (006 FR-007).
- The page uses the platform's existing name ("Education Platform") and visual style; no new logo or brand
  assets are part of this feature.
- The page addresses students only: no "teach with us" message, contact address or teacher request form.
  Teachers stay accounts that an Admin sets up.
- Analytics and conversion tracking are out of scope.
- Legal pages (terms, privacy) linked from the footer are out of scope unless they already exist.
