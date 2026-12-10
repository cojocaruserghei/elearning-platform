# Feature Specification: WYSIWYG Markdown Editor for Course Descriptions, Sessions and FAQ

**Feature Branch**: `026-wysiwyg-course-description`

**Created**: 2026-12-09

**Status**: Draft

**Input**: User description: "Creating new course should have WYSIWYG Markdown editor for description. For admin and for teacher"

**Depends on**:
- [007-course-management-ui](../007-course-management-ui/spec.md): the course form, the 4,000-character description limit
  and today's Markdown text box with Write and Preview tabs (007 FR-003).
- [003-course-sessions](../003-course-sessions/spec.md): the session form and its 4,000-character description.
- The course FAQ (course details, FAQ tab): the answer field, 4,000 characters.

## Clarifications

### Session 2026-12-09

- Q: Should the new editor replace today's Markdown box only for course descriptions, or also for session
  descriptions and FAQ answers? → A: Also for session descriptions and FAQ answers: every place that uses today's
  Markdown box.
- Q: When an existing text contains something the editor can't show as formatting (an image, raw HTML or a table),
  how should it open? → A: In the Markdown view, with a note that it contains formatting the editor can't show;
  the formatted view stays available but warns that those parts will become plain text.
- Q: When Markdown text (for example `**Week 1**` or `- item`) is pasted into the formatted view, should it become
  formatting or stay as pasted? → A: It becomes formatting; undo right after the paste turns it back into the pasted
  characters.
- Q: Should the toolbar offer only what the pages already display, or also code blocks and strikethrough? → A: Only
  what the pages already display; code blocks and strikethrough are out of scope.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Format a new course's description as you type (Priority: P1)

A teacher creating a course writes its description in an editor that shows the formatting directly: bold text
looks bold, a list looks like a list, a heading looks like a heading. A toolbar and the usual keyboard shortcuts
apply the formatting, so the teacher never has to know Markdown. When the course is saved, the description is
stored as Markdown, exactly as today, and the course page shows it the same way. The course card and the catalog card keep showing their short preview as today (bold, italic and inline code only).

An Admin creating a course for a teacher uses the same editor.

**Why this priority**: this is the request. Writing Markdown by hand and switching to Preview to check it is the
main difficulty with today's form.

**Independent Test**: as a teacher, create a course whose description uses a heading, bold and italic text, a
bulleted and a numbered list, a link and a quote, using only the toolbar. Save, then open the course page: the description
looks as it did in the editor. The course card still shows its short preview, as today.

**Acceptance Scenarios**:

1. **Given** a teacher on the new-course form, **When** they select a word and choose Bold, **Then** the word
   appears bold in the editor at once, with no separate preview step.
2. **Given** an Admin on the new-course form, **When** they format the description and save the course for a
   teacher, **Then** the course's description shows the same formatting on the course page.
3. **Given** a description written with the editor, **When** the course is saved, **Then** what is stored is
   Markdown that today's course page shows the same, and that the course card previews as today.
4. **Given** a teacher using only the keyboard, **When** they press the usual shortcuts (for example Ctrl+B for
   bold, Ctrl+I for italic) or move through the toolbar with Tab and arrow keys, **Then** they can apply every
   formatting option without a mouse.

---

### User Story 2 - Edit an existing description in the same editor (Priority: P2)

A teacher (for their own course) or an Admin (for any course) opens a course's details to change the description.
The existing description, written earlier as plain Markdown, opens in the same editor with its formatting shown,
and saving keeps the formatting the editor supports.

**Why this priority**: courses already have descriptions written in Markdown. They must open correctly, or the
new editor would damage existing content.

**Independent Test**: take a course whose description was saved with today's Markdown box (heading, list, link,
emphasis), open its details, save without changes: the stored description reads the same and shows the same.

**Acceptance Scenarios**:

1. **Given** a course whose description uses headings, lists, links, quotes, inline code and emphasis, **When** a
   teacher opens its details, **Then** the editor shows that formatting.
2. **Given** that course, **When** the teacher saves without editing, **Then** the course page shows the same
   description as before.
3. **Given** a description that uses Markdown the editor cannot show (for example an image, raw HTML or a table),
   **When** it opens in the editor, **Then** it opens in the Markdown view with a note saying so, and saving it
   unchanged keeps it exactly as it was.
4. **Given** that description in the Markdown view, **When** the user switches to the formatted view, **Then** they
   are warned that those parts will become plain text, and nothing changes unless they continue.

---

### User Story 3 - The same editor for session descriptions and FAQ answers (Priority: P2)

A teacher or Admin writing a session's description, or answering a question in a course's FAQ, gets the same
formatted editor, with the same toolbar, shortcuts, Markdown view and limits.

**Why this priority**: these screens use the same Markdown box today. One editor everywhere means one way of
writing for teachers and no screen left behind.

**Independent Test**: schedule a session with a formatted description and add an FAQ answer with a list and a
link, using only the toolbar; open the course as an enrolled student: both show the formatting.

**Acceptance Scenarios**:

1. **Given** the session form (new or edit), **When** the teacher formats the description, **Then** it is saved as
   Markdown and shows formatted wherever session descriptions show today.
2. **Given** the FAQ answer form (new or edit), **When** the teacher formats the answer, **Then** it is saved as
   Markdown and shows formatted on the course's FAQ tab.
3. **Given** an existing session description or FAQ answer, **When** it opens in the editor and is saved without
   changes, **Then** it displays as before.

---

### User Story 4 - See and edit the Markdown source (Priority: P3)

A teacher or Admin who knows Markdown can switch the editor to a "Markdown" view, change the source directly, and
switch back to the formatted view without losing anything.

**Why this priority**: some teachers already write Markdown and paste it from other places; they should not lose
the way they work today. It is not needed for the main goal.

**Independent Test**: type `**Week 1**` in the Markdown view, switch to the formatted view: "Week 1" shows bold.
Make it italic too, switch back: the source shows the Markdown for both.

**Acceptance Scenarios**:

1. **Given** the formatted view, **When** the user switches to the Markdown view, **Then** they see the Markdown
   that will be saved.
2. **Given** changes in the Markdown view, **When** the user switches back, **Then** the formatted view shows them.

### Edge Cases

- **Reaching the limit**: the counter counts the Markdown that will be saved (4,000 characters in all three places, as
  today), so
  formatting characters count too. Over the limit, the counter turns red and saving is refused with today's message;
  nothing typed is cut off silently.
- **Pasting from a word processor or a web page**: headings, bold, italic, lists, links and quotes are kept; other
  styling (fonts, colours, sizes, tables, images) is dropped, keeping the text.
- **Pasting plain Markdown into the formatted view**: it becomes formatting (`**Week 1**` shows bold, `- item` a
  list item); undo right after the paste turns it back into the pasted characters. Markdown the editor can't show
  stays as text.
- **Unsafe links**: a link to anything other than a web address (`http`, `https`) or an email address (`mailto`) is
  refused when added, and such a link in an old description is shown without being clickable, as today.
- **Empty description**: allowed, as today; the editor shows a short placeholder.
- **Leaving with unsaved changes**: the form warns as it does today.
- **Small screens**: the toolbar wraps or scrolls and stays usable at 360 pixels wide.
- **Slow device or long description**: typing stays smooth up to the 4,000-character limit.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The new-course form MUST offer a formatted (WYSIWYG) editor for the description, for Teachers and for
  Admins.
- **FR-002**: The editor MUST offer exactly: headings (two levels), bold, italic, bulleted list, numbered list, link,
  quote and inline code, each from a toolbar and from a keyboard shortcut where one is usual. These are the formats
  the pages already display; nothing else is offered.
- **FR-003**: The text MUST be saved as Markdown that the existing full displays (course page, session details,
  FAQ tab) show without change. The course card and the catalog card keep their short preview, unchanged.
- **FR-004**: Existing Markdown descriptions MUST open in the editor with their supported formatting shown, and
  saving without changes MUST NOT change how the description is displayed.
- **FR-005**: A text containing Markdown the editor cannot show (images, raw HTML, tables) MUST open in the Markdown
  view with a note explaining why, and MUST be saved unchanged when not edited. Switching such a text to the
  formatted view MUST first warn that those parts will become plain text; nothing is ever dropped silently.
- **FR-006**: The 4,000-character limit MUST count the saved Markdown, with a live counter, and saving MUST be
  refused above it, as today.
- **FR-007**: Links MUST be limited to `http`, `https` and `mailto` addresses.
- **FR-008**: The editor MUST offer a Markdown view that shows and edits the source, and switching views MUST NOT
  lose content.
- **FR-009**: Pasted content MUST keep only the formatting of FR-002 and keep all of its text. Pasted Markdown text
  MUST become that formatting, and an undo right after the paste MUST restore the pasted characters.
- **FR-010**: The editor MUST be usable with the keyboard alone and with a screen reader: labelled toolbar buttons
  that announce whether they are active, and a labelled editing area linked to the counter and any error.
- **FR-011**: All new text (toolbar labels, view names, placeholder, link dialog) MUST be translated into en, ro
  and ru.
- **FR-012**: The editor MUST also be used where the description of an existing course is edited (course details),
  so a description is never edited in two different ways.
- **FR-013**: The same editor MUST replace today's Markdown box for session descriptions (new and edit) and FAQ
  answers (new and edit), with each field's existing limit; after this feature no screen uses the old box.

### Key Entities

- **Course** (existing): its description stays Markdown text of at most 4,000 characters.
- **Course session** (existing): its description stays Markdown text of at most 4,000 characters.
- **FAQ item** (existing): its answer stays Markdown text of at most 4,000 characters.
- No new data in any of them.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Write a description when creating a course | ✅ | ✅ | ❌ | Admin creates for a chosen teacher; a teacher creates their own course |
| Edit an existing course's description | ✅ | own only | ❌ | course.TeacherId == current user, unless Admin |
| Write or edit a session description | ✅ | own courses | ❌ | unchanged from today's session form |
| Write or edit an FAQ answer | ✅ | own courses | ❌ | unchanged from today's FAQ form |
| See the formatted text | ✅ | ✅ | ✅ | unchanged: who sees courses, sessions and FAQ today |

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**: New course (Teacher and Admin), Course details (description field), the session
  form (new and edit) on the Sessions tab, the FAQ item form (new and edit) on the FAQ tab.
- **Who sees it**: Teachers and Admins, on the screens they can already open; no new routes.
- **Empty / loading / error states**: placeholder when empty; today's validation messages for the limit; the
  form's existing save errors.
- **Localization**: toolbar labels and tooltips, the two view names, the placeholder and the link dialog in en, ro
  and ru.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A teacher who has never used Markdown can write a description with a heading, a list and a link in
  under 2 minutes, without opening a preview or help text.
- **SC-002**: Every existing course description, session description and FAQ answer opens and saves without any
  change to how it is displayed (checked on all of them in the local database).
- **SC-003**: Every formatting option of FR-002 can be applied with the keyboard alone.
- **SC-004**: Text written in the editor displays identically in the full displays: the course page, session details
  and the FAQ tab. The course card and catalog card previews are unchanged.
- **SC-005**: Typing shows each character within 50 ms on a typical laptop, even near the 4,000-character limit.

## Assumptions

- The stored format stays Markdown, so no data changes, migrations or API changes are needed; only the editing
  screen changes.
- The display side is unchanged. The full displays (course page, session details, FAQ tab) are the reference for
  what a text looks like; the course card and catalog card keep their short preview of bold, italic and inline
  code.
- Images, tables, colours, code blocks and strikethrough stay out of scope: the display side does not show them
  today (Clarifications 2026-12-09).
- The Markdown view (US3) replaces today's Write/Preview tabs: the formatted view is itself the preview.
- Desktop and mobile browsers the app already supports are in scope.
