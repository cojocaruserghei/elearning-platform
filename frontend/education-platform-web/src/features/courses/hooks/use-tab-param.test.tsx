import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { describe, expect, it } from 'vitest'

import { revealTab, useTabParam } from './use-tab-param'

// 021 research R2.

const TABS = ['one', 'two', 'three'] as const
type Tab = (typeof TABS)[number]

const TAB_PARAMS = ['item'] as const

const parse = (value: string | null): Tab => (value === 'two' || value === 'three' ? value : 'one')

function Harness() {
    const { active, select, onKeyDown, tabRef } = useTabParam({ tabs: TABS, parse, defaultTab: 'one', tabParams: TAB_PARAMS })
    const location = useLocation()

    return (
        <div>
            <div role="tablist">
                {TABS.map(tab => (
                    <button
                        key={tab}
                        ref={tabRef(tab)}
                        type="button"
                        role="tab"
                        aria-selected={tab === active}
                        tabIndex={tab === active ? 0 : -1}
                        onClick={() => select(tab)}
                        onKeyDown={onKeyDown}
                    >
                        {tab}
                    </button>
                ))}
            </div>
            <output data-testid="search">{location.search}</output>
        </div>
    )
}

function renderAt(entry: string) {
    render(
        <MemoryRouter initialEntries={[entry]}>
            <Harness />
        </MemoryRouter>,
    )
}

const selected = () => screen.getByRole('tab', { selected: true }).textContent

describe('revealTab', () => {
    const box = (left: number, right: number) => () => ({ left, right }) as DOMRect

    it.each([
        ['hidden on the right', 250, 340, 100, 140],
        ['hidden on the left', -30, 60, 100, 70],
        ['in view', 10, 90, 100, 100],
    ])('scrolls only the row for a tab %s', (_, left, right, before, after) => {
        const row = document.createElement('div')
        const tab = document.createElement('button')
        row.append(tab)
        row.getBoundingClientRect = box(0, 300)
        tab.getBoundingClientRect = box(left, right)
        row.scrollLeft = before

        revealTab(tab)

        expect(row.scrollLeft).toBe(after)
    })
})

describe('useTabParam', () => {
    it("removes a tab's own parameter when a tab is chosen, and keeps the others", () => {
        renderAt('/x?tab=two&item=5&other=1')

        fireEvent.click(screen.getByRole('tab', { name: 'three' }))

        expect(screen.getByTestId('search').textContent).toBe('?tab=three&other=1')
    })
    it('reads the tab from the address through the parser', () => {
        renderAt('/x?tab=three')
        expect(selected()).toBe('three')
    })

    it('uses the default for a missing or unknown value', () => {
        renderAt('/x?tab=bogus')
        expect(selected()).toBe('one')
    })

    it('writes the tab and keeps other parameters', () => {
        renderAt('/x?keep=1')
        fireEvent.click(screen.getByRole('tab', { name: 'two' }))

        expect(selected()).toBe('two')
        expect(screen.getByTestId('search')).toHaveTextContent('?keep=1&tab=two')
    })

    it('removes the parameter for the default tab', () => {
        renderAt('/x?tab=two&keep=1')
        fireEvent.click(screen.getByRole('tab', { name: 'one' }))

        expect(screen.getByTestId('search')).toHaveTextContent('?keep=1')
        expect(screen.getByTestId('search').textContent).not.toContain('tab=')
    })

    it('moves with the arrow keys, wrapping, and with Home and End', () => {
        renderAt('/x')

        fireEvent.keyDown(screen.getByRole('tab', { name: 'one' }), { key: 'ArrowLeft' })
        expect(selected()).toBe('three')
        expect(document.activeElement).toBe(screen.getByRole('tab', { name: 'three' }))

        fireEvent.keyDown(screen.getByRole('tab', { name: 'three' }), { key: 'ArrowRight' })
        expect(selected()).toBe('one')

        fireEvent.keyDown(screen.getByRole('tab', { name: 'one' }), { key: 'End' })
        expect(selected()).toBe('three')

        fireEvent.keyDown(screen.getByRole('tab', { name: 'three' }), { key: 'Home' })
        expect(selected()).toBe('one')
        expect(document.activeElement).toBe(screen.getByRole('tab', { name: 'one' }))
    })
})
