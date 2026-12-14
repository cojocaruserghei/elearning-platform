import { useEffect, useId, useRef } from 'react'
import { useTranslation } from 'react-i18next'

import { formatDateTime } from '../../../lib/date-time'
import { useCourseSessions } from '../../course-sessions/hooks/use-course-sessions'
import { useFaq } from '../../faq/hooks/use-faq'
import { useMaterials } from '../../materials/hooks/use-materials'
import { useCourseRecordings } from '../../recordings/hooks/use-recordings'
import { formatDuration } from '../../recordings/replay'
import { newSourceDraft, type SourceDraft, type SourceProblem } from '../source-draft'
import type { QuestionSourceKind } from '../types'
import { ChatMessagePicker } from './ChatMessagePicker'

const KINDS: readonly QuestionSourceKind[] = ['Recording', 'Document', 'Faq', 'ChatMessage']

const FIELD = 'block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400'

interface Choice {
    id: string
    label: string
    durationSeconds?: number | null
}

interface ChoiceList {
    /** Missing until the list has loaded. */
    choices: Choice[] | undefined
    isError: boolean
    retry: () => void
}

interface SourcePickerProps {
    courseId: string
    value: SourceDraft | null
    problem: SourceProblem | null
    onChange: (value: SourceDraft | null) => void
}

/**
 * What the question is about: a kind, then an item, from the lists the other tabs show (contracts/questions-ui.md
 * "Student: ask form" item 2). Native fields only, so the keyboard alone is enough.
 */
export function SourcePicker({ courseId, value, problem, onChange }: SourcePickerProps) {
    const { t } = useTranslation()
    const id = useId()
    const container = useRef<HTMLDivElement>(null)
    const lists = useSourceChoices(courseId)

    useEffect(() => {
        if (problem) {
            container.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
        }
    }, [problem])

    const list = value && lists[value.kind]
    const isChat = value?.kind === 'ChatMessage'
    const timeInvalid = problem?.field === 'time'
    const itemInvalid = problem?.field === 'item'
    // Of a chat, the list has the sessions; the message comes after.
    const listInvalid = itemInvalid && (!isChat || value.classroomId === null)
    const error = problem && (
        <p id={`${id}-error`} role="alert" className="text-sm text-red-700">{t(problem.key)}</p>
    )

    const pick = (itemId: string) => {
        if (!value) {
            return
        }

        const choice = list?.choices?.find(item => item.id === itemId)
        onChange(isChat
            ? { ...value, classroomId: choice?.id ?? null, itemId: null }
            : { ...value, itemId: choice?.id ?? null, durationSeconds: choice?.durationSeconds ?? null })
    }

    return (
        <div ref={container} className="space-y-3">
            <div className="space-y-2">
                <label htmlFor={`${id}-kind`} className="text-sm font-medium text-slate-700">{t('questions.source.kindLabel')}</label>
                <select
                    id={`${id}-kind`}
                    value={value?.kind ?? ''}
                    onChange={event => onChange(event.target.value
                        ? newSourceDraft(event.target.value as QuestionSourceKind)
                        : null)}
                    className={FIELD}
                >
                    <option value="">{t('questions.source.none')}</option>
                    {KINDS.map(kind => {
                        const empty = lists[kind].choices?.length === 0
                        const name = t(`questions.source.kinds.${kind}`)

                        return (
                            <option key={kind} value={kind} disabled={empty}>
                                {empty ? t('questions.source.notAvailable', { kind: name }) : name}
                            </option>
                        )
                    })}
                </select>
            </div>

            {list && !list.choices && (list.isError
                ? (
                    <p role="alert" className="text-sm text-red-700">
                        {t('questions.source.loadError')}
                        <button type="button" onClick={list.retry} className="ml-2 font-medium underline">{t('common.retry')}</button>
                    </p>
                )
                : <div className="h-10 animate-pulse rounded-lg bg-slate-100" aria-busy="true" aria-label={t('common.loading')} />)}

            {value && list?.choices && (
                <div className="space-y-2">
                    <label htmlFor={`${id}-item`} className="text-sm font-medium text-slate-700">
                        {t(isChat ? 'questions.source.session' : `questions.source.kinds.${value.kind}`)}
                    </label>
                    <select
                        id={`${id}-item`}
                        value={(isChat ? value.classroomId : value.itemId) ?? ''}
                        onChange={event => pick(event.target.value)}
                        aria-invalid={listInvalid}
                        aria-describedby={listInvalid ? `${id}-error` : undefined}
                        className={FIELD}
                    >
                        <option value="">{t('questions.source.choose')}</option>
                        {list.choices.map(item => <option key={item.id} value={item.id}>{item.label}</option>)}
                    </select>
                    {listInvalid && error}
                </div>
            )}

            {isChat && value.classroomId && (
                <>
                    <ChatMessagePicker
                        key={value.classroomId}
                        classroomId={value.classroomId}
                        value={value.itemId}
                        errorId={itemInvalid ? `${id}-error` : undefined}
                        onChange={itemId => onChange({ ...value, itemId })}
                    />
                    {itemInvalid && error}
                </>
            )}

            {value?.kind === 'Recording' && value.itemId && (
                <div className="space-y-2">
                    <label htmlFor={`${id}-time`} className="text-sm font-medium text-slate-700">{t('questions.source.time')}</label>
                    <input
                        id={`${id}-time`}
                        type="text"
                        autoComplete="off"
                        value={value.time}
                        onChange={event => onChange({ ...value, time: event.target.value })}
                        aria-invalid={timeInvalid}
                        aria-describedby={timeInvalid ? `${id}-time-hint ${id}-error` : `${id}-time-hint`}
                        className={`${FIELD} sm:max-w-40`}
                    />
                    <p id={`${id}-time-hint`} className="text-xs text-slate-500">
                        {t('questions.source.timeHint', { duration: formatDuration(value.durationSeconds ?? 0) })}
                    </p>
                    {timeInvalid && error}
                </div>
            )}
        </div>
    )
}

/** What can be chosen for each kind. Of a chat message, the sessions that have a chat. */
function useSourceChoices(courseId: string): Record<QuestionSourceKind, ChoiceList> {
    const { i18n } = useTranslation()
    const recordings = useCourseRecordings(courseId)
    const materials = useMaterials(courseId)
    const faq = useFaq(courseId)
    const sessions = useCourseSessions(courseId)

    const list = (query: { isError: boolean; refetch: () => unknown }, choices: Choice[] | undefined): ChoiceList =>
        ({ choices, isError: query.isError, retry: () => void query.refetch() })
    const withDate = (title: string, date: string) => `${title} · ${formatDateTime(date, i18n.language)}`

    return {
        Recording: list(recordings, recordings.data?.recordings
            .filter(item => item.status === 'Ready')
            .map(item => ({
                id: item.id,
                label: withDate(item.sessionTitle, item.startedAt),
                durationSeconds: item.durationSeconds,
            }))),
        Document: list(materials, materials.data?.materials
            .filter(item => item.scanStatus === 'Clean')
            .map(item => ({ id: item.id, label: item.title ?? item.fileName }))),
        Faq: list(faq, faq.data?.items.map(item => ({ id: item.id, label: item.question }))),
        ChatMessage: list(sessions, sessions.data?.flatMap(item => item.hasChat && item.classroomId
            ? [{ id: item.classroomId, label: withDate(item.title, item.startsAt) }]
            : [])),
    }
}
