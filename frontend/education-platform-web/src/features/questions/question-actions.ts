import type { Question, QuestionCourse, QuestionRole } from './types'

/** Why nobody can write now; the keys are in `questions.writingOff`. */
export type WritingOffReason = 'notPublished' | 'archived' | 'studentLeft'

export interface QuestionActions {
    write: boolean
    /** Set exactly when `write` is false. */
    writingOff: WritingOffReason | null
    resolve: boolean
    /** The teacher's own replies. */
    correct: boolean
    remove: boolean
}

/** Why a student can't ask or write in the course, or null when they can. */
export function studentWritingOff(courseStatus: QuestionCourse['status']): WritingOffReason | null {
    if (courseStatus === 'Archived') {
        return 'archived'
    }

    return courseStatus === 'Published' ? null : 'notPublished'
}

/** What the viewer may do (contracts/questions-ui.md "Conversation" item 4). The API checks it again. */
export function getQuestionActions(
    question: Pick<Question, 'status' | 'hasReply' | 'student'>,
    courseStatus: QuestionCourse['status'],
    role: QuestionRole,
): QuestionActions {
    const archived = courseStatus === 'Archived'
    const resolved = question.status === 'Resolved'

    if (role === 'student') {
        const writingOff = studentWritingOff(courseStatus)

        return {
            write: writingOff === null,
            writingOff,
            resolve: !archived && !resolved,
            correct: false,
            remove: !archived && !question.hasReply,
        }
    }

    const writingOff = archived ? 'archived' : question.student?.isEnrolled ? null : 'studentLeft'

    return {
        write: writingOff === null,
        writingOff,
        resolve: writingOff === null && !resolved,
        correct: writingOff === null,
        remove: false,
    }
}
