import { fireEvent, render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import type { CourseSizeGroup } from '../types'
import { CourseSizeChart } from './CourseSizeChart'

const groups: CourseSizeGroup[] = [
    { key: 'none', minStudents: 0, maxStudents: 0, courseCount: 1 },
    { key: 'small', minStudents: 1, maxStudents: 10, courseCount: 5 },
    { key: 'medium', minStudents: 11, maxStudents: 50, courseCount: 0 },
    { key: 'large', minStudents: 51, maxStudents: null, courseCount: 1 },
]

describe('CourseSizeChart', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('describes the four groups in order, also the empty one', () => {
        render(<CourseSizeChart groups={groups} />)

        expect(screen.getByRole('img')).toHaveAccessibleName(
            'Courses by enrolled students. 0 students: 1 courses; 1–10 students: 5 courses; ' +
            '11–50 students: 0 courses; 51+ students: 1 courses',
        )
        expect(screen.getAllByTestId(/^bar-/)).toHaveLength(3)
        expect(screen.queryByRole('link')).not.toBeInTheDocument()
    })

    it('shows the same values as a table', () => {
        render(<CourseSizeChart groups={groups} />)

        fireEvent.click(screen.getByRole('button', { name: /^Show as table/ }))

        expect(screen.getAllByRole('row').slice(1).map(row => row.textContent)).toEqual(['01', '1–105', '11–500', '51+1'])
    })
})
