import { fireEvent, render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import { DashboardSection } from './DashboardSection'

const loaded = { isPending: false, isError: false, isFetching: false, refetch: vi.fn() }

describe('DashboardSection', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows its content under its title', () => {
        render(<DashboardSection title="Courses" query={loaded}>content</DashboardSection>)

        expect(screen.getByRole('region', { name: 'Courses' })).toHaveTextContent('content')
        expect(screen.getByRole('heading', { level: 3, name: 'Courses' })).toBeInTheDocument()
    })

    it('shows a placeholder while loading', () => {
        render(<DashboardSection title="Courses" query={{ ...loaded, isPending: true }}>content</DashboardSection>)

        expect(screen.getByRole('status')).toHaveTextContent('Loading...')
        expect(screen.queryByText('content')).not.toBeInTheDocument()
    })

    it('shows the empty message', () => {
        render(
            <DashboardSection title="Courses" query={loaded} isEmpty emptyMessage="No courses yet">content</DashboardSection>,
        )

        expect(screen.getByText('No courses yet')).toBeInTheDocument()
        expect(screen.queryByText('content')).not.toBeInTheDocument()
    })

    it('shows an error and loads again', () => {
        const refetch = vi.fn()
        render(<DashboardSection title="Courses" query={{ ...loaded, isError: true, refetch }}>content</DashboardSection>)

        expect(screen.getByRole('alert')).toHaveTextContent('This section could not be loaded.')
        fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

        expect(refetch).toHaveBeenCalledOnce()
    })
})
