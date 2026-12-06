import { useSyncExternalStore } from 'react'

/** Below the `md` breakpoint (768 px) the week view shows one day (010 contracts/schedule-page.md). */
const NARROW_QUERY = '(max-width: 767px)'

function subscribe(onChange: () => void) {
    const media = window.matchMedia(NARROW_QUERY)
    media.addEventListener('change', onChange)

    return () => media.removeEventListener('change', onChange)
}

function getSnapshot() {
    return window.matchMedia(NARROW_QUERY).matches
}

export function useNarrowScreen(): boolean {
    return useSyncExternalStore(subscribe, getSnapshot, () => false)
}
