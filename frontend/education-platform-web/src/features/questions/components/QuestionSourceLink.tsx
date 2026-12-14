import { FileText, HelpCircle, MessageSquare, Video, type LucideIcon } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { useDownloadMaterial } from '../../materials/hooks/use-material-actions'
import { formatDuration } from '../../recordings/replay'
import { classroomChatPath } from '../../schedule/classroom-link'
import type { QuestionSource, QuestionSourceKind } from '../types'

const ICONS: Record<QuestionSourceKind, LucideIcon> = {
    Recording: Video,
    Document: FileText,
    Faq: HelpCircle,
    ChatMessage: MessageSquare,
}

const LINK = 'inline-flex max-w-full items-start gap-1.5 text-left text-sm text-blue-700 hover:underline disabled:opacity-50'

/** What the question is about, as text: the names are the ones from when it was asked (029 FR-004, FR-006). */
export function QuestionSourceLabel({ source }: { source: QuestionSource }) {
    const { t } = useTranslation()
    const Icon = ICONS[source.kind]
    const text = source.kind === 'Recording' && source.timeSeconds !== null ? 'RecordingAt' : source.kind

    return (
        <>
            <Icon aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
            <span className="line-clamp-2 min-w-0 break-words">
                {t(`questions.source.about.${text}`, {
                    title: source.title,
                    time: formatDuration(source.timeSeconds ?? 0),
                    sender: source.senderName,
                    excerpt: source.excerpt,
                })}
                {!source.available && ` · ${t('questions.source.gone')}`}
            </span>
        </>
    )
}

/** Opens the source, or downloads a document (research R8); plain text once the item is gone. */
export function QuestionSourceLink({ courseId, source }: { courseId: string; source: QuestionSource }) {
    if (!source.available) {
        return (
            <p className="flex items-start gap-1.5 text-sm text-slate-600">
                <QuestionSourceLabel source={source} />
            </p>
        )
    }

    return source.kind === 'Document'
        ? <DocumentButton courseId={courseId} source={source} />
        : <Link to={sourcePath(courseId, source)} className={LINK}><QuestionSourceLabel source={source} /></Link>
}

function sourcePath(courseId: string, { kind, itemId, timeSeconds, classroomId }: QuestionSource): string {
    switch (kind) {
        case 'Recording':
            return timeSeconds === null ? `/recordings/${itemId}` : `/recordings/${itemId}?t=${timeSeconds}`
        case 'ChatMessage':
            return `${classroomChatPath(classroomId!)}?message=${itemId}`
        default:
            return `/courses/${courseId}?tab=faq&item=${itemId}`
    }
}

function DocumentButton({ courseId, source }: { courseId: string; source: QuestionSource }) {
    const { t } = useTranslation()
    const download = useDownloadMaterial(courseId)

    return (
        <div>
            <button
                type="button"
                onClick={() => download.mutate(source.itemId)}
                disabled={download.isPending}
                className={LINK}
            >
                <QuestionSourceLabel source={source} />
            </button>
            {download.isError && <p role="alert" className="mt-1 text-sm text-red-700">{t('materials.downloadError')}</p>}
        </div>
    )
}
