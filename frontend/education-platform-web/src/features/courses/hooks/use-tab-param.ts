import { useCallback, useRef } from 'react'
import type { KeyboardEvent } from 'react'
import { useSearchParams } from 'react-router-dom'

interface UseTabParamOptions<T extends string> {
    tabs: readonly T[]
    parse: (value: string | null) => T
    defaultTab: T
    param?: string
}

/**
 * A tab kept in `?tab=` (021 research R2). The default tab is not written to the address, changes replace
 * the history entry, and ArrowLeft, ArrowRight (wrapping), Home and End move and focus the selected tab,
 * as on the management view.
 */
export function useTabParam<T extends string>({ tabs, parse, defaultTab, param = 'tab' }: UseTabParamOptions<T>) {
    const [searchParams, setSearchParams] = useSearchParams()
    const active = parse(searchParams.get(param))
    const refs = useRef<Partial<Record<T, HTMLButtonElement | null>>>({})

    const select = useCallback((tab: T) => {
        setSearchParams(params => {
            const next = new URLSearchParams(params)

            if (tab === defaultTab) {
                next.delete(param)
            } else {
                next.set(param, tab)
            }

            return next
        }, { replace: true })
    }, [defaultTab, param, setSearchParams])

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
