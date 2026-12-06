import { describe, expect, it } from 'vitest'

import { classroomChatPath, classroomPath } from './classroom-link'

// 010 research R8 and 017 research R3: Join opens the classroom page.
describe('classroomPath', () => {
    it('links to the classroom page', () => {
        expect(classroomPath('7c9e6679-7425-40de-944b-e07fc1f90ae7')).toBe('/classrooms/7c9e6679-7425-40de-944b-e07fc1f90ae7')
    })

    it('links to the read-only chat of a finished session', () => {
        expect(classroomChatPath('7c9e6679-7425-40de-944b-e07fc1f90ae7')).toBe('/classrooms/7c9e6679-7425-40de-944b-e07fc1f90ae7/chat')
    })
})
