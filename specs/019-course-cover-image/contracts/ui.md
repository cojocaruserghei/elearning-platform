# Contract: UI (019)

## CourseCover (shared component)

- A 16:9 box (`aspect-ratio: 16 / 9`, `object-fit: cover`) with `loading="lazy"` and an empty `alt` (the
  title next to it names the course).
- It shows the picture when `coverUrl` is set and loads; otherwise `CoverPlaceholder`.
- **CoverPlaceholder**:
  - Up to two initials from the course title, on one of 8 background colours chosen by a stable hash of
    the title.
  - The same title always gets the same colour; the text contrast meets WCAG AA.

## Where covers show

| Screen | Size | Position |
|--------|------|----------|
| Catalog card (`CatalogCourseCard`) | card | Top of the card, edge to edge, above the title |
| "My courses" and Admin list card (`CourseCard`) | card | Same |
| Catalog details (`/catalog/:id`) | banner | Full-width banner above the title |
| Course page (`/courses/:id`) | banner | Full-width banner above the header |

## CoverEditor (course page, details area; owner and Admins only)

1. **No cover**: placeholder preview and a "Choose picture" button. With a cover: the current cover,
   "Change picture" and "Remove cover".
2. **Choosing**:
   - Pictures other than JPEG, PNG or WebP, over 5 MB, or below 640 × 360 are refused at once with an
     inline message, and nothing is uploaded.
3. **Framing** (dialog):
   - The picture with a 16:9 frame (`react-easy-crop`), starting centred and as large as fits.
   - A zoom slider, and the help text "Drag to move, zoom to resize".
   - Arrow keys move the frame.
   - A small card preview.
   - "Save" and "Cancel".
4. **Saving**: the upload shows progress. Then "Checking picture…" shows on the editor, and the course
   query polls every 3 seconds while `coverUploadStatus` is `Scanning`, for at most 2 minutes.
5. **Rejected**: "This file was rejected." with a Dismiss button. The current cover or placeholder
   stays. Dismiss hides the message for the current page view only. The server keeps `Rejected` until
   the next upload or remove, so the message shows again on the next visit; choosing a new picture or
   removing the cover clears it. Only the owner and Admins see it.
6. **Remove**: a confirm dialog, then the placeholder.
7. **Errors**: a 400 or 413 problem shows its message inline; any other error shows a toast.

## Translations (en, ro, ru)

New keys `courseCover.*`:

- choose, change, remove, removeConfirm (title and body)
- frameTitle, frameHelp, zoom, save, cancel
- checking, rejected
- the file rules (types, max size, min size)
- tooSmall, tooLarge, wrongType, uploadFailed
- placeholderLabel (screen-reader text where the placeholder stands alone)
