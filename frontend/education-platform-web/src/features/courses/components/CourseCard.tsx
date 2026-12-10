import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Trash2 } from 'lucide-react'

import { MarkdownPreview } from '../../../components/ui/MarkdownContent'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { CourseCover } from '../../course-covers/components/CourseCover'
import { getCourseActions, type CourseViewer } from '../course-actions'
import type { Course } from '../types'
import { DeleteCourseDialog } from './DeleteCourseDialog'
import { InactiveTeacherBadge } from './InactiveTeacherBadge'

interface CourseCardProps {
    course: Course
    viewer: CourseViewer | null
}

/** One course in `/courses`: status badge, and Delete on a Draft the viewer manages (007 US1, US3). */
export function CourseCard({ course, viewer }: CourseCardProps) {
    const { t, i18n } = useTranslation()
    const [confirmDelete, setConfirmDelete] = useState(false)
    const canDelete = viewer !== null && getCourseActions(course, viewer).includes('delete')

    return (
        <article className="relative flex flex-col overflow-hidden rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-blue-300 hover:shadow-md">
            {/* 019 FR-009: the cover, edge to edge above the title; the title link stays the card's name. */}
            {/* The wrapper bleeds past the card's padding; a block with negative margins grows to fill it. */}
            <div className="-mx-5 -mt-5 mb-4">
                <CourseCover url={course.coverUrl} title={course.title} />
            </div>

            <div className="flex items-start justify-between gap-3">
                <h3 className="font-semibold text-slate-900">
                    {/* The stretched link makes the whole card clickable; Delete sits above it. */}
                    <Link to={`/courses/${course.id}`} className="after:absolute after:inset-0 focus-visible:outline-none">
                        {course.title}
                    </Link>
                </h3>

                <StatusBadge status={course.status} />
            </div>

            {/* 016 FR-004: the teacher's name; list items carry it. */}
            {course.teacherDisplayName !== undefined && (
                <p className="mt-1 flex flex-wrap items-center gap-2 text-sm text-slate-600">
                    {course.teacherDisplayName || t('courses.unknownTeacher')}
                    {/* 027 FR-017: the API sends false to Admins only. */}
                    {course.teacherIsActive === false && <InactiveTeacherBadge />}
                </p>
            )}

            <p className="mt-3 line-clamp-3 min-h-12 text-sm text-slate-500">
                {course.description
                    ? <MarkdownPreview>{course.description}</MarkdownPreview>
                    : t('courses.noDescription')}
            </p>

            <div className="mt-5 flex items-center justify-between gap-3 border-t border-slate-100 pt-4">
                <p className="text-xs text-slate-400">
                    {t('courses.updatedAt', {
                        date: new Date(course.updatedAt).toLocaleDateString(i18n.language),
                    })}
                </p>

                {canDelete && (
                    <button
                        type="button"
                        onClick={() => setConfirmDelete(true)}
                        className="relative z-10 inline-flex items-center gap-1 rounded-md px-2 py-1 text-xs font-medium text-red-600 hover:bg-red-50"
                    >
                        <Trash2 aria-hidden="true" className="size-3.5" />
                        {t('courses.delete.button')}
                        <span className="sr-only">: {course.title}</span>
                    </button>
                )}
            </div>

            {canDelete && (
                <DeleteCourseDialog
                    open={confirmDelete}
                    courseId={course.id}
                    courseTitle={course.title}
                    onClose={() => setConfirmDelete(false)}
                />
            )}
        </article>
    )
}
