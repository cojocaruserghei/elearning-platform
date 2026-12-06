import { describe, expect, it } from 'vitest'

import { classroomPath } from './classroom-link'

// 010 research R8, US2 AC3: Join stays hidden until 004's classroom page exists.
describe('classroomPath', () => {
    it('has no classroom page to link to yet', () => {
        expect(classroomPath('7c9e6679-7425-40de-944b-e07fc1f90ae7')).toBeNull()
    })
})
