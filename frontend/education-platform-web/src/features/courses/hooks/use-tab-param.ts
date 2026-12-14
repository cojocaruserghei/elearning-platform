import { useCallback, useEffect, useRef } from 'react'
import type { KeyboardEvent } from 'react'
import { useSearchParams } from 'react-router-dom'

interface UseTabParamOptions<T extends string> {
    tabs: readonly T[]
    parse: (value: string | null) => T
    defaultTab: T
    param?: string
    /** Parameters that belong to one tab; choosing a tab removes them. */
    tabParams?: readonly string[]
    /** Changes when the tabs get wider or narrower, with the language or when a number on one loads. */
    widthKey?: string
}

const NO_PARAMS: readonly string[] = []

/**
 * Scrolls a row of tabs sideways until the tab is in view, for rows wider than the screen (029). The page
 * itself doesn't move, as it would with `scrollIntoView`.
 */
export function revealTab(tab: HTMLElement | null | undefined) {
    const row = tab?.parentElement
    if (!tab || !row) {
        return
    }

    const rowBox = row.getBoundingClientRect()
    const tabBox = tab.getBoundingClientRect()

    if (tabBox.left < rowBox.left) {
        row.scrollLeft -= rowBox.left - tabBox.left
    } else if (tabBox.right > rowBox.right) {
        row.scrollLeft += tabBox.right - rowBox.right
    }
}

/**
 * A tab kept in `?tab=` (021 research R2). The default tab is not written to the address, changes replace
 * the history entry, and ArrowLeft, ArrowRight (wrapping), Home and End move and focus the selected tab,
 * as on the management view.
 */
export function useTabParam<T extends string>({
    tabs, parse, defaultTab, param = 'tab', tabParams = NO_PARAMS, widthKey,
}: UseTabParamOptions<T>) {
    const [searchParams, setSearchParams] = useSearchParams()
    const active = parse(searchParams.get(param))
    const refs = useRef<Partial<Record<T, HTMLButtonElement | null>>>({})

    useEffect(() => revealTab(refs.current[active]), [active, widthKey])

    const select = useCallback((tab: T) => {
        setSearchParams(params => {
            const next = new URLSearchParams(params)

            if (tab === defaultTab) {
                next.delete(param)
            } else {
                next.set(param, tab)
            }

            tabParams.forEach(name => next.delete(name))

            return next
        }, { replace: true })
    }, [defaultTab, param, setSearchParams, tabParams])

    const onKeyDown = (event: KeyboardEvent<HTMLElement>) => {
        const index = tabs.indexOf(active)
        let next: number | null = null

        if (event.key === 'ArrowRight') next = (index + 1) % tabs.length
        if (event.key === 'ArrowLeft') next = (index - 1 + tabs.length) % tabs.length
        if (event.key === 'Home') next = 0
        if (event.key === 'End') next = tabs.length - 1

        if (next !== null) {
            event.preventDefault()
            const tab = tabs[next]!
            refs.current[tab]?.focus()
            select(tab)
        }
    }

    const tabRef = (tab: T) => (element: HTMLButtonElement | null) => {
        refs.current[tab] = element
    }

    return { active, select, onKeyDown, tabRef }
}
