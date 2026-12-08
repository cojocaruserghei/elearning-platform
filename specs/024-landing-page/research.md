# Research: Landing Page (024)

Decisions for [plan.md](plan.md). The spec has no open clarification; these settle how the page is built.

## R1. Where the page lives and how `/` chooses

- **Decision**: a new top-level route `/` in `App.tsx`, placed before the protected `/*` catch-all, renders a small
  `HomeRoute` switch. With an access token in storage it renders what `/` renders today (`ProtectedRoute` →
  `AppLayout` → `DashboardPage`); without one it renders `LandingPage` inside `GuestLayout`. The `/` entry inside
  the protected routes is removed, since the new route always matches first.
- **Rationale**: React Router ranks the static `/` above the `/*` splat, so no other route changes. It mirrors
  `CatalogLayoutSwitch` (006), which already picks the layout from `tokenStorage.getAccessToken()`, so "signed
  in" means the same thing on both pages (spec FR-001, User Story 3).
- **Alternatives considered**: a separate `/welcome` address with `/` redirecting guests to it (an extra redirect,
  and shared links to the main address would not show the page); rendering the landing page from inside
  `ProtectedRoute` (mixes public and protected concerns).

## R2. Which courses and how they load

- **Decision**: `useCatalogCourses({ page: 1, pageSize: 6 })`, the existing hook over
  `GET /api/catalog/courses`, with no `search` and no `sort`, so the catalog's default order applies (next
  session soonest, undated last, 006 FR-004; 020 default `next`).
- **Rationale**: matches clarification 1 exactly, with no backend change; the query key is the catalog's own
  (`catalogQueryKeys.list`), and the existing retry rule (no retry on 404/429) applies.
- **Alternatives considered**: a new "featured" endpoint (rejected by clarification 1); fetching a bigger page
  and choosing on the client (wasted data, a second ordering rule).

## R3. Course cards

- **Decision**: reuse `CatalogCourseCard` (006, 019) unchanged; the landing page lays them out in a responsive
  grid (1 column on phones, 2 on tablets, 3 on desktops). Loading shows 6 placeholder cards of the same size.
- **Rationale**: one card design for a course everywhere (spec Assumptions); the card already links to
  `/catalog/{id}`, which carries the 006 enroll flow (FR-004).
- **Alternatives considered**: a larger "hero" card style for the landing page (a second design to maintain).

## R4. Header and the destinations of "Log in", "Sign up" and "Create a free account"

- **Decision**:
  - `GuestLayout` gets an optional `signUpReturnTo` prop; when given, the header's sign-up link uses it instead
    of the current page. The landing page passes `/catalog`, and its own "Create a free account" buttons use
    `withReturnTo('/register', '/catalog')` (FR-007, clarification 4).
  - The header keeps its existing labels, "Log in" and "Sign up" (`catalog.logIn`, `catalog.signUp`), so the
    catalog pages are unchanged. "Log in" keeps the current page as `returnTo`; on `/` that is `/`, which after sign-in is the dashboard
    (FR-007). `withReturnTo` already drops a `returnTo` of `/`.
  - The `GuestLayout` logo now links to `/` instead of `/catalog`, so the landing page is the guests' home
    from the catalog too.
- **Rationale**: register already honours `returnTo` for password and Google sign-up (006 FR-009, 023), so
  FR-007 needs no change to the sign-up pages.
- **Alternatives considered**: a separate landing-page header (duplicates the language picker and links).

## R5. Sign-out destination

- **Decision**: `useLogout` navigates to `/` instead of `/login` (User Story 3, scenario 2). With the token
  cleared, `/` shows the landing page.
- **Rationale**: one-line change; the session-expiry path in `api-client` is not a sign-out and is unchanged.

## R6. Course search

- **Decision**: a small search form (`role="search"`, one labelled input, max length
  `CATALOG_SEARCH_MAX_LENGTH`) that navigates to `/catalog?` + `writeCatalogFilters({ search, sort: 'next' })`.
  An empty search opens `/catalog`.
- **Rationale**: reuses 020's address format, so the catalog page reads the search with no change (FR-006).

## R7. Page title and description (FR-010)

- **Decision**:
  - A small hook, `src/lib/use-document-metadata.ts`, sets `document.title` and the existing
    `<meta name="description">` from translations (`landing.meta.title`, `landing.meta.description`) while the
    landing page is shown, follows language changes and restores the previous values when the page goes.
  - `index.html` gets the English title "Education Platform" and the English description as defaults, for
    link previews and crawlers that do not run scripts.
- **Rationale**: no new package (no `react-helmet`). *(Changed during implementation, 2026-12-08.)* React 19's
  `<title>` and `<meta>` elements were the first choice, but React adds them to `<head>` next to the ones in
  `index.html`: `document.title` keeps reading the first `<title>`, so the tab would not change, and the page
  would carry two descriptions. Updating the existing tags avoids both. The previous `index.html` title was the
  template's `education-platform-web`.
- **Alternatives considered**: React 19 `<title>`/`<meta>` elements (see above); removing the `index.html` tags so
  React's would be the only ones (no defaults for link previews); `react-helmet-async` (a new dependency for two
  tags); server-side rendering (out of scope for a Vite SPA).

## R8. Text, languages and the headline

- **Decision**: a new `landing.*` group in `en`, `ro` and `ru` translation files: the page texts (headline
  "Live online courses with real teachers", one-sentence description, the two actions, search label and
  placeholder, section titles, the three steps with a title and a sentence each, the closing call, empty and
  error messages, meta title and description, footer line). The header keeps its existing keys. Fixed text, no Admin editing (clarification 3).
  The header's language picker already exists in `GuestLayout`, and the chosen language carries into sign-up
  as today.
- **Rationale**: the project's i18n convention (constitution VII).

## R9. Error and empty states

- **Decision**: while loading, 6 placeholder cards; with zero items, a "New courses are coming soon" panel; on
  error, a short message with a "Try again" button (`refetch`) and the "Browse all courses" link. The headline,
  steps and calls to action never depend on the course request (FR-011).
- **Rationale**: the catalog's `CatalogRequestError` shows full-page 404/429 handling meant for the catalog page;
  a smaller inline state fits a section of the landing page. A 429 shows the same inline message.

## R10. Accessibility and layout

- **Decision**:
  - `GuestLayout` gets two more optional props: `fullWidth` (no padding on `<main>`, so the hero can run edge to
    edge) and `footer` (rendered after `<main>` in a `<footer>`, so it is the page's footer landmark rather than
    a footer nested in `<main>`). `HomeRoute` passes both for the landing page; the catalog pages pass neither.
  - One `<h1>` (the headline), `<h2>` per section, landmarks (`header`, `main` and `footer`, all from the
    layout), visible focus rings matching the app's `focus-visible:ring-indigo-500`, decorative icons
  `aria-hidden`, colour contrast at least 4.5:1 for text. Layout tested at 360 px width with no sideways scroll.
- **Rationale**: FR-012 and SC-005; the same pattern the catalog and login pages already pass.

## R11. Tests

- **Decision**: Vitest + Testing Library:
  - `LandingPage.test.tsx`: headline and actions; cards from a mocked catalog list (6 max, request made with
    page 1, size 6, no sort); empty state; error state with retry; search navigates to the catalog with the
    search; sign-up links carry `returnTo=/catalog`; no e-mail address in the rendered page.
  - `HomeRoute.test.tsx`: with a token, the dashboard path; without, the landing page.
  - `use-logout.test.ts` (new; none exists): navigates to `/`.
  - `GuestLayout.test.tsx` (new; none exists): the sign-up link uses `signUpReturnTo` when given, the page otherwise; the logo links
    to `/`.
- **Rationale**: constitution VI and the frontend test runner that exists since 022/023.

## R12. Performance

- **Decision**: no new dependency, no new image assets beyond the existing course covers (lazy-loaded by
  `CourseCover`), one API request of 6 items. The landing page is part of the main bundle (it is the first
  page guests see), not lazy-loaded.
- **Rationale**: SC-002 (readable within 2 seconds); a lazy chunk would add a round trip on the first view.

## R13. Data safety

- **Decision**: the page renders only `CatalogCourseItem` fields (006 FR-002, FR-007), which hold no e-mail,
  user id or count of students. No new API, so no new data exposure (FR-008, SC-003).
