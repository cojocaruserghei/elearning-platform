import { useEffect, useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useSearchParams } from 'react-router-dom'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { SessionsTab } from '../../course-sessions/components/SessionsTab'
import { StudentsTab } from '../../enrollments/components/StudentsTab'
import { FaqTab } from '../../faq/components/FaqTab'
import { InvitationsTab } from '../../invitations/components/InvitationsTab'
import { MaterialsTab } from '../../materials/components/MaterialsTab'
import { QuestionsTab } from '../../questions/components/QuestionsTab'
import { useQuestions } from '../../questions/hooks/use-questions'
import { RecordingsSection } from '../../recordings/components/RecordingsSection'
import { getCourseActions, type CourseViewer } from '../course-actions'
import { revealTab } from '../hooks/use-tab-param'
import type { Course } from '../types'
import { CourseDetailsTab } from './CourseDetailsTab'
import { CourseStatusActions } from './CourseStatusActions'

/**
 * The tabs that ship now (research R1). Materials and FAQ (012) follow Students, then Questions (029) and
 * Recordings (013); Questions and Invitations (008) are shown only to the course's teacher.
 */
const ALL_TABS = ['details', 'sessions', 'students', 'materials', 'faq', 'questions', 'recordings', 'invitations'] as const
type Tab = (typeof ALL_TABS)[number]

type Viewer = CourseViewer & { isTeacher: boolean }

/** 029 FR-016: the questions are the course's teacher's, who may be an Admin too, but never any other Admin's. */
function seesQuestions(course: Course, viewer: Viewer): boolean {
    return course.teacherId === viewer.id && viewer.isTeacher
}

/** 008 FR-001: only the course's teacher invites; Admins never see the tab. */
function seesInvitations(course: Course, viewer: Viewer): boolean {
    return course.teacherId === viewer.id && !viewer.isAdmin
}

function visibleTabs(course: Course, viewer: Viewer): readonly Tab[] {
    return ALL_TABS.filter(tab =>
        (tab !== 'questions' || seesQuestions(course, viewer)) &&
        (tab !== 'invitations' || seesInvitations(course, viewer)))
}

interface CourseManagementViewProps {
    course: Course
    viewer: Viewer
}

/** The owner's and Admin's view of a course (007 US2, FR-005, research R9). */
export function CourseManagementView({ course, viewer }: CourseManagementViewProps) {
    const { t, i18n } = useTranslation()
    const [searchParams, setSearchParams] = useSearchParams()
    const tabParam = searchParams.get('tab')
    const tabs = visibleTabs(course, viewer)
    const activeTab: Tab = tabs.includes(tabParam as Tab) ? tabParam as Tab : 'details'
    const [dirty, setDirty] = useState(false)
    const [pendingTab, setPendingTab] = useState<Tab | null>(null)
    const tabRefs = useRef<Partial<Record<Tab, HTMLButtonElement | null>>>({})

    const actions = getCourseActions(course, viewer)

    const questions = useQuestions(course.id, { enabled: seesQuestions(course, viewer) })
    const waitingCount = questions.isError ? 0 : questions.data?.waitingCount ?? 0

    useEffect(() => revealTab(tabRefs.current[activeTab]), [activeTab, waitingCount, i18n.language])

    // Closing or reloading the page with unsaved changes (research R8). In-app links aren't guarded.
    useEffect(() => {
        if (!dirty) {
            return
        }

        const warn = (event: BeforeUnloadEvent) => event.preventDefault()
        window.addEventListener('beforeunload', warn)

        return () => window.removeEventListener('beforeunload', warn)
    }, [dirty])

    const goTo = (tab: Tab) => {
        setDirty(false)
        setPendingTab(null)
        setSearchParams(params => {
            const next = new URLSearchParams(params)
            next.set('tab', tab)
            next.delete('question')
            next.delete('item')
            return next
        }, { replace: true })
    }

    const requestTab = (tab: Tab) => {
        if (tab === activeTab) {
            return
        }

        if (dirty) {
            setPendingTab(tab)
            return
        }

        goTo(tab)
    }

    const onTabKeyDown = (event: KeyboardEvent<HTMLButtonElement>) => {
        const index = tabs.indexOf(activeTab)
        let next: number | null = null

        if (event.key === 'ArrowRight') next = (index + 1) % tabs.length
        if (event.key === 'ArrowLeft') next = (index - 1 + tabs.length) % tabs.length
        if (event.key === 'Home') next = 0
        if (event.key === 'End') next = tabs.length - 1

        if (next !== null) {
            event.preventDefault()
            const tab = tabs[next]!
            tabRefs.current[tab]?.focus()
            requestTab(tab)
        }
    }

    return (
        <div className="space-y-6">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
                <div className="min-w-0 space-y-2">
                    <Link to="/courses" className="text-sm text-slate-500 hover:text-slate-700">
                        ← {t('courses.backToCourses')}
                    </Link>
                    <div className="flex flex-wrap items-center gap-3">
                        <h2 className="text-2xl font-semibold tracking-tight break-words text-slate-900">{course.title}</h2>
                        <StatusBadge status={course.status} />
                    </div>
                </div>
                <CourseStatusActions course={course} actions={actions} />
            </div>

            <div role="tablist" aria-label={t('courses.manage.tabsLabel')} className="flex gap-1 overflow-x-auto overflow-y-hidden border-b border-slate-200">
                {tabs.map(tab => {
                    const selected = tab === activeTab

                    return (
                        <button
                            key={tab}
                            ref={element => { tabRefs.current[tab] = element }}
                            type="button"
                            role="tab"
                            id={`course-tab-${tab}`}
                            aria-selected={selected}
                            aria-controls={`course-panel-${tab}`}
                            tabIndex={selected ? 0 : -1}
                            onClick={() => requestTab(tab)}
                            onKeyDown={onTabKeyDown}
                            className={`-mb-px inline-flex items-center gap-2 border-b-2 px-4 py-2 text-sm font-medium whitespace-nowrap ${selected
                                ? 'border-blue-600 text-blue-700'
                                : 'border-transparent text-slate-500 hover:text-slate-700'}`}
                        >
                            {t(`courses.manage.tabs.${tab}`)}{' '}
                            {tab === 'questions' && waitingCount > 0 && (
                                <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs text-amber-800 tabular-nums">
                                    {waitingCount}{' '}
                                    <span className="sr-only">{t('questions.waitingLabel')}</span>
                                </span>
                            )}
                        </button>
                    )
                })}
            </div>

            <div role="tabpanel" id={`course-panel-${activeTab}`} aria-labelledby={`course-tab-${activeTab}`} tabIndex={0}>
                {activeTab === 'details' && (
                    <CourseDetailsTab
                        course={course}
                        canEdit={actions.includes('edit')}
                        isAdmin={viewer.isAdmin}
                        onDirtyChange={setDirty}
                    />
                )}
                {activeTab === 'sessions' && (
                    <SessionsTab courseId={course.id} courseStatus={course.status} onDirtyChange={setDirty} />
                )}
                {activeTab === 'students' && <StudentsTab courseId={course.id} courseStatus={course.status} />}
                {activeTab === 'materials' && <MaterialsTab courseId={course.id} courseStatus={course.status} />}
                {activeTab === 'faq' && <FaqTab courseId={course.id} courseStatus={course.status} />}
                {activeTab === 'questions' && <QuestionsTab course={course} />}
                {activeTab === 'recordings' && <RecordingsSection courseId={course.id} asTab />}
                {activeTab === 'invitations' && <InvitationsTab courseId={course.id} courseStatus={course.status} />}
            </div>

            {pendingTab && (
                <ConfirmDialog
                    open
                    destructive
                    title={t('courses.manage.discardTitle')}
                    message={t('courses.manage.discardMessage')}
                    confirmLabel={t('courses.manage.discard')}
                    onCancel={() => setPendingTab(null)}
                    onConfirm={() => goTo(pendingTab)}
                />
            )}
        </div>
    )
}
