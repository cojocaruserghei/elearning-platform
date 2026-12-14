/**
 * A `ref` for the element a link names: brings it into view and focuses it once, when it appears (029
 * contracts/questions-ui.md "Other screens"). The element must be focusable.
 */
export function showLinked(element: HTMLElement | null): void {
    element?.focus({ preventScroll: true })
    element?.scrollIntoView?.({ block: 'center' })
}
