import { useCallback, useState } from 'react'

/**
 * An element's width in pixels, so a chart can draw at its real size and keep its text readable on narrow
 * screens. Attach `ref` to the element to measure.
 */
export function useElementWidth(initialWidth: number) {
    const [width, setWidth] = useState(initialWidth)

    const ref = useCallback((element: HTMLElement | null) => {
        if (!element || typeof ResizeObserver === 'undefined') {
            return
        }

        const observer = new ResizeObserver(([entry]) => {
            // 0 while hidden: keep the last size.
            if (entry && entry.contentRect.width > 0) {
                setWidth(entry.contentRect.width)
            }
        })
        observer.observe(element)

        return () => observer.disconnect()
    }, [])

    return { ref, width }
}
