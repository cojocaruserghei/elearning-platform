import { fireEvent, render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import type { EnrollmentTrend } from '../types'
import { EnrollmentTrendChart } from './EnrollmentTrendChart'

const trend: EnrollmentTrend = {
    range: 'Last30Days',
    timeZone: 'Europe/Chisinau',
    periods: [
        { periodStart: '2026-12-09', enrollments: 1, registrations: 2 },
        { periodStart: '2026-12-10', enrollments: 0, registrations: 0 },
        { periodStart: '2026-12-11', enrollments: 5, registrations: 3 },
    ],
    totals: { enrollments: 6, registrations: 5 },
    generatedAt: '2026-12-11T09:30:00Z',
}

const lastPoint = 'Dec 11, 2026, Enrollments: 5, Student registrations: 3'

describe('EnrollmentTrendChart', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows both series with a legend, their totals and different line styles', () => {
        render(<EnrollmentTrendChart trend={trend} />)

        expect(screen.getAllByRole('listitem').map(item => item.textContent)).toEqual([
            'Enrollments6',
            'Student registrations5',
        ])
        expect(screen.getByTestId('line-enrollments')).not.toHaveAttribute('stroke-dasharray')
        expect(screen.getByTestId('line-registrations')).toHaveAttribute('stroke-dasharray')
    })

    it('names every point with its period and both values', () => {
        render(<EnrollmentTrendChart trend={trend} />)

        expect(screen.getAllByRole('img').map(point => point.getAttribute('aria-label'))).toEqual([
            'Dec 9, 2026, Enrollments: 1, Student registrations: 2',
            'Dec 10, 2026, Enrollments: 0, Student registrations: 0',
            lastPoint,
        ])
    })

    it('shows the values of the hovered point', () => {
        render(<EnrollmentTrendChart trend={trend} />)
        expect(screen.queryByTestId('trend-tooltip')).not.toBeInTheDocument()

        fireEvent.pointerEnter(screen.getByRole('img', { name: lastPoint }))

        expect(screen.getByTestId('trend-tooltip')).toHaveTextContent('Dec 11, 20265Enrollments3Student registrations')
    })

    it('moves between the points with the keyboard', () => {
        render(<EnrollmentTrendChart trend={trend} />)
        const points = screen.getAllByRole('img')
        expect(points.map(point => point.getAttribute('tabindex'))).toEqual(['-1', '-1', '0'])

        points[2]!.focus()
        fireEvent.keyDown(points[2]!, { key: 'ArrowLeft' })
        expect(points[1]).toHaveFocus()
        expect(screen.getByTestId('trend-tooltip')).toHaveTextContent('Dec 10, 2026')

        fireEvent.keyDown(points[1]!, { key: 'Home' })
        expect(points[0]).toHaveFocus()
        fireEvent.keyDown(points[0]!, { key: 'ArrowLeft' })
        expect(points[0]).toHaveFocus()

        fireEvent.keyDown(points[0]!, { key: 'Escape' })
        expect(screen.queryByTestId('trend-tooltip')).not.toBeInTheDocument()
    })

    it('shows the same values as a table', () => {
        render(<EnrollmentTrendChart trend={{ ...trend, range: 'Last12Weeks' }} />)

        fireEvent.click(screen.getByRole('button', { name: /^Show as table/ }))

        expect(screen.getByRole('row', { name: 'Week of Dec 11, 2026 5 3' })).toBeInTheDocument()
        expect(screen.getAllByRole('row')).toHaveLength(4)
    })
})
