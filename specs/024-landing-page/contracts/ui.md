# UI Contract: Landing Page (024)

**API**: none new. The page reads `GET /api/catalog/courses?page=1&pageSize=6` as defined in
[006 contracts](../../006-public-course-catalog/contracts/) and 020; Backend changes nothing.

## Route `/`

| Visitor | Renders |
|---------|---------|
| No access token in storage | `GuestLayout` (with `signUpReturnTo="/catalog"`, `fullWidth`, `footer={<LandingFooter />}`) → `LandingPage` |
| Access token in storage | `ProtectedRoute` → `AppLayout` → `DashboardPage` (unchanged) |

Every other route keeps its current guard. Sign-out (`useLogout`) ends on `/`.

## `GuestLayout` changes (shared with the catalog pages)

- New optional prop `signUpReturnTo?: string`. When set, the header's "Sign up" link is
  `withReturnTo('/register', signUpReturnTo)`; otherwise it stays `withReturnTo('/register', <current page>)`.
- The logo links to `/` (was `/catalog`).
- New optional prop `fullWidth?: boolean`. When true, `<main>` has no padding, so a page can run sections edge
  to edge; otherwise the padding stays as it is (catalog pages pass nothing).
- New optional prop `footer?: ReactNode`, rendered after `<main>` inside a `<footer>` element, so it is the
  page's footer landmark. Without it, no footer renders (as today).
- Language picker, "Log in" and "Sign up" labels unchanged (`catalog.logIn`, `catalog.signUp`).

## `LandingPage` sections, top to bottom

1. **Hero**
   - `<h1>`: `landing.hero.title` ("Live online courses with real teachers").
   - Paragraph: `landing.hero.description`.
   - Primary link button `landing.hero.signUp` ("Create a free account") → `/register?returnTo=%2Fcatalog`.
   - Secondary link button `landing.hero.browse` ("Browse all courses") → `/catalog`.
   - Search form, `role="search"`, labelled `landing.search.label`; input `type="search"`, placeholder
     `landing.search.placeholder`, `maxLength` 200; a submit button `landing.search.submit`. Submit navigates to
     `/catalog?search=<trimmed text>` (020 format via `writeCatalogFilters`), or `/catalog` when empty.
2. **Courses**, `<h2>` `landing.courses.title` ("Open courses")
   - Loading: 6 placeholder cards, `aria-busy="true"` on the list.
   - Items: up to 6 `CatalogCourseCard` in a list (`<ul>`), 1/2/3 columns at phone/tablet/desktop widths.
   - Empty: `landing.courses.empty` ("New courses are coming soon.").
   - Error (any failure, including 429): `landing.courses.error` with a button `landing.courses.retry` that
     calls `refetch`.
   - Always: link `landing.courses.browseAll` ("Browse all courses") → `/catalog`.
3. **How it works**, `<h2>` `landing.steps.title`, an ordered list of three steps, each with a title and a
   sentence: `landing.steps.account.*`, `landing.steps.enroll.*`, `landing.steps.learn.*` (join live classes and
   watch recordings).
4. **Closing call**: `<h2>` `landing.cta.title`, sentence `landing.cta.description`, link button
   `landing.hero.signUp` → `/register?returnTo=%2Fcatalog`.
5. **Footer** (`LandingFooter`, passed to `GuestLayout`'s `footer` prop, so it sits outside `<main>`):
   `landing.footer.copyright` with the current year and the brand (`catalog.brand`).

Each section sets its own horizontal padding and a centred maximum width, since `fullWidth` removes the
layout's padding.

## Document metadata

- Set through `useDocumentMetadata` (updates the existing `index.html` tags, restores them on leaving).
- Tab title: `landing.meta.title` (e.g. "Education Platform: live online courses").
- `<meta name="description">` content: `landing.meta.description` (one sentence, at most 160 characters).
- `index.html` defaults: `<title>Education Platform</title>` and the English description.

## Translation keys (en, ro, ru)

`landing.hero.{title,description,signUp,browse}`, `landing.search.{label,placeholder,submit}`,
`landing.courses.{title,empty,error,retry,browseAll}`, `landing.steps.title`,
`landing.steps.{account,enroll,learn}.{title,description}`, `landing.cta.{title,description}`,
`landing.footer.copyright`, `landing.meta.{title,description}`.

Romanian and Russian headline: a natural translation of "Live online courses with real teachers", checked by a
fluent reader during implementation.

## Accessibility

- One `<h1>`; `<h2>` per section; landmarks `header` (layout), `main` (layout) and `footer` (layout's `footer`
  slot, outside `<main>`).
- Every link and button has a visible focus ring (`focus-visible:ring-2 focus-visible:ring-indigo-500`) and a
  touch target of at least 44 px high.
- Decorative icons `aria-hidden="true"`; text contrast at least 4.5:1.
- No sideways scrolling at 360 px width.
