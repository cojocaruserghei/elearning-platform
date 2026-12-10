# Quickstart: WYSIWYG Markdown Editor (026)

How to check the feature end to end. Contract: [contracts/markdown-editor.md](contracts/markdown-editor.md).

## Prerequisites

- The API and the web app running (`http://localhost:5173`).
- A Teacher with a course, and an Admin, signed in by the user.
- Some existing texts written with the old box: a course description with headings, a nested list, a quote, a link
  and emphasis; one with an image line (`![alt](https://example.com/a.png)`) or an HTML tag.

## Automated checks

From `frontend/education-platform-web`: `npm run lint`, `npm run build`, `npm test`. No backend files change, so
the .NET gates only need to stay green.

## Scenarios

### S1. New course with formatting (US1, FR-001–FR-003, SC-001)

1. As a Teacher, open New course. Write a description with a heading, bold, italic, both list types, a link and a
   quote, using only the toolbar.
2. Expected: each format shows at once. Save; the course page shows the same. The course card shows its short
   preview as before (bold, italic and inline code only).
3. Repeat as an Admin creating a course for the Teacher.

### S2. Keyboard only (FR-010, SC-003)

Without the mouse: Tab into the toolbar, move with the arrow keys, apply each format; then use the shortcuts of
research R2 in the text. Expected: every format can be applied; a screen reader announces the button names and
whether they are on.

### S3. Existing text (US2, FR-004, SC-002)

1. Open Course details for the course with the rich old description. Expected: formatted view, formatting shown,
   no "unsaved changes" warning.
2. Save without editing. Expected: the course page looks the same as before.
3. Open the text with the image or HTML. Expected: Markdown view with the note; switching to Formatted asks first;
   Cancel keeps everything.

### S4. Sessions and FAQ (US3, FR-013)

Create and edit a session description and an FAQ answer with formatting. Expected: the same editor; the Sessions
tab and the FAQ tab show the formatting.

### S5. Markdown view (US4, FR-008)

Type `**Week 1**` in the Markdown view, switch to Formatted: bold. Add italic, switch back: both are in the
Markdown.

### S6. Paste (FR-009)

1. Paste from a word processor a text with a heading, bold, a coloured word and a table. Expected: heading and bold
   kept; colour and table gone, their text kept.
2. Paste `**Week 1**` and `- item` as plain text. Expected: bold and a list; one undo shows the asterisks and dash.

### S7. Limits and links (FR-006, FR-007)

1. Paste text until the counter passes 4,000. Expected: the counter turns red and saving shows today's message.
2. Try a link to `javascript:alert(1)`. Expected: refused with a message. `www.example.com` becomes
   `https://www.example.com`.

### S8. Languages and small screens (FR-011)

Switch to ro and ru: toolbar, views, dialog and notes are translated. At 360 pixels wide the toolbar stays usable.

### S9. Speed (SC-005)

With a description near 4,000 characters, type in the middle of it: characters appear without visible delay.
