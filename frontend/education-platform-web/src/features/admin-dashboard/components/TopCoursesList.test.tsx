import { render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import type { TopCourse } from '../types'
import { TopCoursesList } from './TopCoursesList'

const courses: TopCourse[] = [
    { rank: 1, courseId: 'c1', title: 'Algebra', status: 'Published', teacherDisplayName: 'Maria', enrolledStudents: 1200 },
    { rank: 2, courseId: 'c2', title: 'Biology', status: 'Archived', teacherDisplayName: 'Ion', enrolledStudents: 1 },
]

function renderList(items: TopCourse[]) {
    return render(<MemoryRouter><TopCoursesList courses={items} /></MemoryRouter>)
}

describe('TopCoursesList', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows rank, title, teacher, status and students, and links to the course', () => {
        renderList(courses)

        const [first, second] = screen.getAllByRole('listitem')
        expect(first).toHaveTextContent('1AlgebraMariaPublished1,200 students')
        expect(second).toHaveTextContent('2BiologyIonArchived1 student')
        expect(screen.getByRole('link', { name: 'Algebra' })).toHaveAttribute('href', '/courses/c1')
    })

    it('says when nobody is enrolled', () => {
        renderList([])

        expect(screen.getByText('No enrollments yet')).toBeInTheDocument()
        expect(screen.queryByRole('list')).not.toBeInTheDocument()
    })
})
