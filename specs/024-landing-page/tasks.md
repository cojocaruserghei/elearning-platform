---

description: "Task list for 024 Landing Page"
---

# Tasks: Landing Page

**Input**: Design documents from `/specs/024-landing-page/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ui.md, quickstart.md

**Tests**: Included. Constitution Principle VI asks for tests, and the plan adds Vitest + Testing Library tests
for the landing page, the `/` switch, the guest header and sign-out (research R11).

**Organization**: Tasks are grouped by user story. US1 (see what the platform offers) is the MVP: the landing
page at `/` for guests. US2 (go from the landing page to an enrollment) adds the sign-up destination and the
search. US3 (signed-in users keep their workspace) adds the sign-out change and the checks that signed-in users
still get their dashboard. Frontend agent only; no backend, API or schema change.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)

## Path Conventions (EducationPlatform)

| Area | Path |
|------|------|
| Page | `frontend/education-platform-web/src/pages/` |
| Landing sections | `frontend/education-platform-web/src/features/landing/components/` |
| Layout and route switch | `frontend/education-platform-web/src/components/layout/` |
| Sign-out | `frontend/education-platform-web/src/features/auth/hooks/` |
| Translations | `frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json` |
| Document defaults | `frontend/education-platform-web/index.html` |

## Commands

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: Translation keys every later task uses.

- [X] T001 Add the `landing.*` group from contracts/ui.md "Translation keys" to `frontend/education-platform-web/src/i18n/locales/en/translation.json`: hero (headline "Live online courses with real teachers", description, "Create a free account", "Browse all courses"), search (label, placeholder, submit), courses (title "Open courses", empty "New courses are coming soon.", error, retry, browse all), steps (title, and title + sentence for account, enroll, learn), closing call (title, description), footer copyright with `{{year}}` and `{{brand}}`, meta (title, description of at most 160 characters). CRLF, 2-space indent, written with `json.dumps(ensure_ascii=False, indent=2)`
- [X] T002 [P] Add the same `landing.*` keys, translated, to `frontend/education-platform-web/src/i18n/locales/ro/translation.json` (CRLF, 2-space indent)
- [X] T003 [P] Add the same `landing.*` keys, translated, to `frontend/education-platform-web/src/i18n/locales/ru/translation.json` (CRLF, 2-space indent)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The `/` switch and the guest header option that the landing page sits in.

- [X] T004 [P] Write `frontend/education-platform-web/src/components/layout/GuestLayout.test.tsx`: the logo links to `/`; without `signUpReturnTo` the "Sign up" link carries the current page as `returnTo`; with `signUpReturnTo="/catalog"` it is `/register?returnTo=%2Fcatalog`; "Log in" keeps the current page; with `fullWidth` the `<main>` has no padding classes; a `footer` prop renders inside a `<footer>` that is a sibling of `<main>`, not inside it, and nothing renders without it (contracts/ui.md "GuestLayout changes")
- [X] T005 Add the optional `signUpReturnTo?: string` prop to `frontend/education-platform-web/src/components/layout/GuestLayout.tsx` (used by the header's sign-up link through `withReturnTo('/register', …)`), the optional `fullWidth?: boolean` (drops the padding on `<main>`) and `footer?: ReactNode` (rendered in a `<footer>` after `<main>`) props (research R10), and point the logo link to `/` instead of `/catalog` (research R4). The catalog pages pass nothing and keep their behaviour
- [X] T006 [P] Write `frontend/education-platform-web/src/components/layout/HomeRoute.test.tsx`: with an access token in storage it renders the dashboard inside the app layout; without one it renders the landing page inside the guest layout (mock `DashboardPage`, `AppLayout` and `LandingPage` to simple markers)
- [X] T007 Create `frontend/education-platform-web/src/components/layout/HomeRoute.tsx`: `tokenStorage.getAccessToken()` ? `<ProtectedRoute><AppLayout><DashboardPage /></AppLayout></ProtectedRoute>` : `<GuestLayout signUpReturnTo="/catalog" fullWidth footer={<LandingFooter />}><LandingPage /></GuestLayout>` (research R1, contracts/ui.md "Route /"). Create a minimal `frontend/education-platform-web/src/pages/LandingPage.tsx` that renders the `<h1>`, and `frontend/education-platform-web/src/features/landing/components/LandingFooter.tsx` with `landing.footer.copyright` (current year, `catalog.brand`), so the route works; US1 fills the page in
- [X] T008 In `frontend/education-platform-web/src/App.tsx`, add `<Route path="/" element={<HomeRoute />} />` before the protected `/*` route and remove the inner `<Route path="/" element={<DashboardPage />} />` (research R1)

**Checkpoint**: Signed out, `/` shows the guest header and the landing headline; signed in, `/` shows the dashboard.

---

## Phase 3: User Story 1 - See what the platform offers (Priority: P1) 🎯 MVP

**Goal**: Signed-out visitors at `/` see the headline, up to 6 Published courses, "how it works" and the two
primary actions.

**Independent Test**: Signed out, open `/`: the headline, "Create a free account", "Browse all courses", up to 6
cards in the catalog's order (no Draft or Archived course) and the three steps show (quickstart S1).

### Tests for User Story 1

- [X] T009 [P] [US1] Write `frontend/education-platform-web/src/pages/LandingPage.test.tsx` (US1 part), mocking `catalogApi.getCatalogCourses`:
  - the `<h1>` is the headline; "Create a free account" and "Browse all courses" links exist;
  - the catalog is requested with `page: 1`, `pageSize: 6` and no `search` or `sort`;
  - 6 returned items give 6 cards, each linking to `/catalog/{id}`;
  - zero items show "New courses are coming soon.";
  - a failing request shows the error and "Try again", which requests again; the headline and actions still show;
  - "Browse all courses" (courses section) links to `/catalog`;
  - three steps render in an ordered list;
  - the rendered page contains no `@` character from the mocked data (FR-008).

### Implementation for User Story 1

- [X] T010 [P] [US1] Create `frontend/education-platform-web/src/features/landing/components/LandingCourses.tsx`: `useCatalogCourses({ page: 1, pageSize: 6 })` (research R2; data-model.md "Read model: catalog course item", request used). Render a `<ul>` of `CatalogCourseCard` (research R3) in a 1/2/3-column grid. Loading: 6 placeholder cards and `aria-busy="true"`. Empty: `landing.courses.empty`. Error: `landing.courses.error` with a `landing.courses.retry` button calling `refetch` (research R9). Always end with the `landing.courses.browseAll` link to `/catalog`. `<h2>` `landing.courses.title`
- [X] T011 [P] [US1] Create `frontend/education-platform-web/src/features/landing/components/LandingSteps.tsx`: the "how it works" `<h2>` and an `<ol>` of the three steps (`landing.steps.{account,enroll,learn}.{title,description}`), then the closing call (`landing.cta.*`) with a "Create a free account" link to `withReturnTo('/register', '/catalog')` (contracts/ui.md sections 3 and 4)
- [X] T012 [P] [US1] Create `frontend/education-platform-web/src/features/landing/components/LandingHero.tsx` without the search yet: `<h1>` `landing.hero.title`, `landing.hero.description`, a primary link `landing.hero.signUp` → `withReturnTo('/register', '/catalog')` and a secondary link `landing.hero.browse` → `/catalog`; 44 px minimum height and `focus-visible:ring-2 focus-visible:ring-indigo-500` on both (contracts/ui.md section 1, "Accessibility")
- [X] T013 [US1] Fill in `frontend/education-platform-web/src/pages/LandingPage.tsx`: `LandingHero`, `LandingCourses`, `LandingSteps` (the footer comes from the layout slot, T007); each section sets its own horizontal padding and centred maximum width because `fullWidth` removes the layout padding (contracts/ui.md); set the tab title and description with `useDocumentMetadata` (research R7, changed during implementation). Not lazy-loaded (research R12)
- [X] T014 [P] [US1] In `frontend/education-platform-web/index.html`, set `<title>Education Platform</title>` and add `<meta name="description" content="…">` with the English `landing.meta.description` text (research R7)

**Checkpoint**: US1 complete; T009 and the Phase 2 tests pass.

---

## Phase 4: User Story 2 - Go from the landing page to an enrollment (Priority: P1)

**Goal**: A visitor reaches an enrollment from a card, signs up into the catalog, signs in into the dashboard and
can search courses from the landing page.

**Independent Test**: quickstart S2 (card → catalog course → sign up → enroll; "Create a free account" ends on
`/catalog`; "Log in" ends on the dashboard; search opens `/catalog?search=…`).

### Tests for User Story 2

- [X] T015 [US2] Extend `frontend/education-platform-web/src/pages/LandingPage.test.tsx` (US2 part):
  - every "Create a free account" link (hero, closing call) is `/register?returnTo=%2Fcatalog`;
  - submitting the search with " popescu " navigates to `/catalog?search=popescu`;
  - submitting an empty search navigates to `/catalog`;
  - the search input has `maxLength` 200 and a visible label.

### Implementation for User Story 2

- [X] T016 [US2] Add the course search to `frontend/education-platform-web/src/features/landing/components/LandingHero.tsx`: a `<form role="search">` with a labelled `type="search"` input (`landing.search.label`, `landing.search.placeholder`), `maxLength` = `CATALOG_SEARCH_MAX_LENGTH` (data-model.md "Front-end state", search text: up to 200 characters) and a submit button `landing.search.submit`. On submit, navigate to `/catalog?` + `writeCatalogFilters({ search, sort: 'next' })`, or `/catalog` when the trimmed text is empty (research R6)
- [X] T017 [US2] Check against data-model.md "Navigation targets" that the header "Sign up" (from T005/T007), the hero and the closing-call links all end on `/catalog` after password and Google sign-up (both honour `returnTo`, 006 FR-009 and 023), and that the header "Log in" on `/` ends on `/`; fix any link that does not, in `frontend/education-platform-web/src/features/landing/components/` or `frontend/education-platform-web/src/components/layout/GuestLayout.tsx`

**Checkpoint**: US1 and US2 work together; LandingPage tests pass.

---

## Phase 5: User Story 3 - Signed-in users keep their workspace (Priority: P2)

**Goal**: Signed-in users still get their dashboard at `/`; signing out ends on the landing page.

**Independent Test**: quickstart S3 (each role sees the dashboard at `/`; sign-out shows the landing page).

### Tests for User Story 3

- [X] T018 [P] [US3] Write `frontend/education-platform-web/src/features/auth/hooks/use-logout.test.ts`: after `useLogout()` runs, the token is cleared, cached queries are removed and the app navigates to `/` with `replace`, also when `authApi.logout` rejects

### Implementation for User Story 3

- [X] T019 [US3] In `frontend/education-platform-web/src/features/auth/hooks/use-logout.ts`, navigate to `/` instead of `/login` (research R5)

**Checkpoint**: All stories work independently; all new tests pass.

---

## Phase 6: Polish & Quality Gates

- [X] T020 Run `npm run lint`, `npm run build` and `npm test` from `frontend/education-platform-web`; fix every failure
- [X] T021 [P] Accessibility and layout pass against contracts/ui.md "Accessibility": one `<h1>`, `<h2>` per section, focus rings, 44 px targets, no sideways scroll at 360 px; adjust `frontend/education-platform-web/src/features/landing/components/*.tsx` as needed
- [ ] T022 Walk through quickstart S1–S6 in the browser (signed out and signed in, en/ro/ru, Lighthouse Accessibility, timing for SC-001 and SC-002); record results and any gaps under "Implementation notes" at the end of `specs/024-landing-page/tasks.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none. T002 and T003 can start once T001 fixes the key names.
- **Foundational (Phase 2)**: after Setup. Blocks every story, because the page needs the `/` route and the
  header option.
- **US1 (Phase 3)**: after Phase 2. The MVP.
- **US2 (Phase 4)**: after US1, because it extends `LandingHero.tsx` and `LandingPage.test.tsx`.
- **US3 (Phase 5)**: after Phase 2 only; independent of US1 and US2 (different files).
- **Polish (Phase 6)**: after all stories.

### Within Each User Story

- Tests are written first and fail before the implementation.
- Section components before `LandingPage.tsx` assembles them.

### Parallel Opportunities

- T002 and T003 (different translation files).
- T004 and T006 (different test files); T005 and T007 after their tests.
- US1: T010, T011, T012 and T014 in parallel, then T013.
- US3 (T018, T019) can run alongside US1 or US2.

## Parallel Example: User Story 1

```text
Task: "Create LandingCourses.tsx in src/features/landing/components/"   (T010)
Task: "Create LandingSteps.tsx in src/features/landing/components/"     (T011)
Task: "Create LandingHero.tsx in src/features/landing/components/"      (T012)
Task: "Set the title and description in index.html"                     (T014)
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 and Phase 2: translations, `/` switch, guest header option.
2. Phase 3: the landing page sections.
3. **Stop and validate**: quickstart S1. Guests now see the platform's courses instead of a sign-in form.

### Incremental Delivery

1. Add US2: sign-up into the catalog and the search (quickstart S2).
2. Add US3: sign-out to the landing page (quickstart S3).
3. Polish: quality gates and the full quickstart.

## Notes

- Frontend agent only (AGENTS.md); the catalog API (006/020) is used as it is.
- New TS/TSX files: LF, 4-space indent, no semicolons, single quotes. Existing files keep their own line endings.
- Translations: CRLF, 2-space indent, written with `json.dumps(ensure_ascii=False, indent=2)`; no NBSP characters.
- Commit only when the user asks.

## Implementation notes

*2026-12-08, `/speckit-implement 024`.*

- **Done**: T001–T021. `npm run lint` clean, `npm run build` OK (Vite's existing warning about a chunk over 500 kB;
  not compared with the build before this feature), `npm test` 82 files / 624 tests passed. New tests:
  `GuestLayout.test.tsx` (5), `HomeRoute.test.tsx` (2), `LandingPage.test.tsx` (13), `use-logout.test.ts` (2).
- **Changes from the plan**:
  - Page title and description: a `useDocumentMetadata` hook in `src/lib/` instead of React 19 `<title>`/`<meta>`
    elements, which would sit after the `index.html` tags and never change the tab (research R7).
  - `src/features/landing/landing-links.ts` holds the sign-up path with `returnTo=/catalog`, shared by the hero,
    the closing call and `HomeRoute`.
  - The courses list shows a labelled placeholder list while loading (`landing.courses.loading`), an extra key.
  - Romanian and Russian tab titles use the translated platform name ("Platforma educațională",
    "Образовательная платформа"), as the header does.
- **Browser check** (built-in browser, signed out, `http://127.0.0.1:5173/`): the 6 cards are exactly the first
  page of `GET /api/catalog/courses?page=1&pageSize=6` (18 Published courses); one `<h1>`, `<h2>`s "Open courses",
  "How it works", "Ready to start learning?"; all three sign-up links are `/register?returnTo=%2Fcatalog`; the
  footer sits outside `<main>`; one description tag; no `@` in the page; no sideways scroll at 360 px; Russian
  and Romanian texts and tab titles switch; the search opens `/catalog?search=…` with the search applied and the
  tab title restored.
- **T022 open**: the rest of quickstart S1–S6 by hand: S2 sign-up and enrollment end to end (creates a real
  account) with the SC-001 timing, S3 with signed-in Student, Teacher and Admin, S4 with the API stopped,
  Lighthouse Accessibility in three languages (SC-005) and the SC-002 timing.
- **T022 walk-through** (built-in browser, `http://127.0.0.1:5173/`):
  - S2.1: card, catalog course, sign up, back to the course, enroll: about 50 s (SC-001). S2.2: "Create a free
    account" ends on `/catalog`. S2.3: "Log in" ends on the dashboard.
  - S3: a Student at `/` gets the dashboard; signing out ends on the landing page.
  - S4: a forced 429 shows the error with "Try again" while the headline and sign-up links stay; once the limit
    passed, "Try again" brought back 6 cards.
  - Found and fixed: `<html lang>` never followed the chosen language (FR-012). `src/i18n/index.ts` now sets it at
    start and on every language change; test `src/i18n/document-language.test.ts`. After the fix: lint clean,
    build OK, 83 files / 625 tests passed.
  - Two throwaway Student accounts ("Landing Walkthrough", "Landing Walkthrough Two") are in the local database.
- **T022 still open**: S3 for a Teacher and an Admin (needs their sign-in), Lighthouse Accessibility in three
  languages at phone and desktop widths (SC-005), the SC-002 timing. S4.1 (empty catalog) and S4.3 (long title)
  were skipped because they change data; unit tests cover the empty state.
