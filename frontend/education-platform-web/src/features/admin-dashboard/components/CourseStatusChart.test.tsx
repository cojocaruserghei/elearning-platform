import { fireEvent, render, screen, within } from '@testing-library/react'
import i18n from 'i18next'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import { CourseStatusChart } from './CourseStatusChart'

describe('CourseStatusChart', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows the count and share of each status and the total', () => {
        render(<CourseStatusChart courses={{ draft: 3, published: 5, archived: 2, total: 10 }} />)

        expect(screen.getAllByRole('listitem').map(item => item.textContent)).toEqual([
            'Published550%',
            'Draft330%',
            'Archived220%',
        ])
        expect(screen.getByText('10 courses in total')).toBeInTheDocument()
        expect(screen.getAllByTestId(/^segment-/)).toHaveLength(3)
    })

    it('draws no segment for a status without courses, but still lists it', () => {
        render(<CourseStatusChart courses={{ draft: 0, published: 4, archived: 0, total: 4 }} />)

        expect(screen.getAllByTestId(/^segment-/)).toHaveLength(1)
        expect(screen.getAllByRole('listitem')[1]).toHaveTextContent('Draft00%')
    })

    it('shows the same values as a table', () => {
        render(<CourseStatusChart courses={{ draft: 3, published: 5, archived: 2, total: 10 }} />)

        fireEvent.click(screen.getByRole('button', { name: /^Show as table/ }))

        const table = screen.getByRole('table', { name: 'Courses by status' })
        expect(within(table).getByRole('row', { name: 'Published 5 50%' })).toBeInTheDocument()
        expect(within(table).getAllByRole('row')).toHaveLength(4)

        fireEvent.click(screen.getByRole('button', { name: /^Show as chart/ }))
        expect(screen.queryByRole('table')).not.toBeInTheDocument()
    })
})
