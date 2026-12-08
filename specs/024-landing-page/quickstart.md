# Quickstart: Landing Page (024)

Proves the feature end to end. Contract: [contracts/ui.md](contracts/ui.md). Data: [data-model.md](data-model.md).

## Prerequisites

- Local services from `compose.yaml`, the API and the web app running; open `http://localhost:5173`.
- At least 7 Published courses with sessions at different dates (so the "6 soonest" rule is visible), one
  Published course with no planned session, and one Draft course.
- A private browser window for the signed-out checks.

## Automated checks

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

The backend is unchanged; its checks only need to stay green if anything else changed.

## Scenarios

### S1. Landing page for guests (US1, FR-001–FR-005, FR-008)

1. Signed out, open `/`. The landing page shows the headline "Live online courses with real teachers", the
   description, "Create a free account", "Browse all courses" and the search.
2. The courses section shows exactly 6 cards, in the same order as the first 6 of `/catalog`. The Draft course
   never appears.
3. "How it works" shows three steps. The footer shows the year and the brand.
4. Signed out, open `/courses`: you are sent to `/login`, as before.

### S2. From the landing page to an enrollment (US2, FR-004, FR-006, FR-007, SC-001)

1. Select a course card: `/catalog/{id}` opens. Press the enroll button, create an account from there: you come
   back to that course, signed in, and can enroll. Time it: under 3 minutes.
2. Sign out (you land on `/`, the landing page). Press "Create a free account" and sign up with a new address
   (or with Google): you land on `/catalog`.
3. Sign out, press "Log in" on the landing page and sign in: you land on the dashboard.
4. Type part of a course title in the search and submit: `/catalog?search=…` opens with matching courses. Submit
   an empty search: `/catalog` opens.

### S3. Signed-in users (US3, SC-006)

1. Signed in as a Student, a Teacher and an Admin in turn, open `/`: each sees their dashboard, as before.
2. Sign out from the app header: the landing page appears.

### S4. Empty, error and edge states (Edge Cases, FR-011)

1. Unpublish every course (or use an empty database): the courses section says "New courses are coming soon";
   the rest of the page works.
2. Stop the API and reload `/` signed out: the courses section shows the error with "Try again"; the headline,
   steps and sign-up links still show. Start the API and press "Try again": the cards appear.
3. Give a course a very long title and description: the title wraps, the description is cut, and the card
   does not overflow.
4. Open an invitation link (008): it still opens the catalog course page.

### S5. Languages, metadata, accessibility and layout (FR-009, FR-010, FR-012, SC-005)

1. Switch to Romanian and Russian in the header: every text on the page, the dates and the browser tab title
   change. Sign up from there: the new account has that language.
2. View the page source: `index.html` has the title "Education Platform" and a description.
3. Tab through the page: every action shows a focus ring, in reading order. Lighthouse (Accessibility) on `/` in
   all three languages, at phone and desktop widths: no failed checks.
4. At 360 px width: no sideways scrolling; cards stack in one column. The hero spans the full width, and the
   footer sits below `<main>` (a screen reader lists it as the page footer).

### S6. Speed and privacy (SC-002, SC-003)

1. With the browser's cache cleared, the page and its cards are readable within 2 seconds on a normal
   connection (DevTools, no throttling beyond "Fast 4G").
2. Search the page's HTML and the catalog response in DevTools: no e-mail address, user id or student count.
