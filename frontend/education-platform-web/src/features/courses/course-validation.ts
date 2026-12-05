import {
    COURSE_DESCRIPTION_MAX_LENGTH,
    COURSE_TITLE_MAX_LENGTH,
    type CourseFormValues,
} from './types'

export type CourseFormMode = 'create' | 'edit'

export type CourseFormErrors = Partial<Record<keyof CourseFormValues, string>>

/**
 * Client validation that matches the API (007 FR-004, data-model.md CourseFormValues). Each error is a
 * translation key. `requireTeacher` is true only when an Admin creates a course.
 */
export function validateCourseForm(values: CourseFormValues, requireTeacher: boolean): CourseFormErrors {
    const errors: CourseFormErrors = {}
    const title = values.title.trim()

    if (title.length === 0) {
        errors.title = 'courses.form.errors.titleRequired'
    } else if (title.length > COURSE_TITLE_MAX_LENGTH) {
        errors.title = 'courses.form.errors.titleTooLong'
    }

    if (values.description.length > COURSE_DESCRIPTION_MAX_LENGTH) {
        errors.description = 'courses.form.errors.descriptionTooLong'
    }

    if (requireTeacher && !values.teacherId) {
        errors.teacherId = 'courses.form.errors.teacherRequired'
    }

    return errors
}

export function hasErrors(errors: CourseFormErrors): boolean {
    return Object.keys(errors).length > 0
}

/** The request body fields: a trimmed title and a description sent as null when blank. */
export function toCourseRequest(values: CourseFormValues) {
    const description = values.description.trim() ? values.description : null

    return { title: values.title.trim(), description }
}
