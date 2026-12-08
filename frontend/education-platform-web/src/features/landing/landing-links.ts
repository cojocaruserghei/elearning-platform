import { withReturnTo } from '../../lib/return-to'

/** Sign-up from the landing page ends on the catalog, so a new student's next step is choosing a course (024 FR-007). */
export const landingSignUpReturnTo = '/catalog'

export const landingSignUpPath = withReturnTo('/register', landingSignUpReturnTo)
