import { useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { EyeOff, LogOut, Square, Volume2 } from 'lucide-react'

import { PageContainer } from '../components/ui/PageContainer'
import { FinishSessionDialog, type FinishSessionDialogTarget } from '../features/live-classes/components/FinishSessionDialog'
import { ObserverChat } from '../features/live-classes/components/ObserverChat'
import { ObserverStage } from '../features/live-classes/components/ObserverStage'
import { useClassroomChat } from '../features/live-classes/hooks/use-classroom-chat'
import { useWatchClassroom } from '../features/live-classes/hooks/use-watch-classroom'
import { runningTimeLabel, useNow } from '../features/live-classes/running-time'
import { useClassroomPresence } from '../features/notifications/realtime/classroom-presence'

const LIVE_CLASSES_PATH = '/live-classes'

type ScreenState = 'connecting' | 'connected' | 'ended' | 'lost' | 'forbidden' | 'notFound' | 'accessLost'

function BackLink() {
    const { t } = useTranslation()

    return (
        <Link
            to={LIVE_CLASSES_PATH}
            className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
        >
            {t('liveClasses.watch.back')}
        </Link>
    )
}

function StateMessage({ message, children }: { message: string, children?: ReactNode }) {
    return (
        <div className="rounded-xl border border-slate-200 bg-white p-8 text-center" role="status">
            <p className="text-slate-700">{message}</p>
            <div className="mt-4 flex justify-center gap-2">{children}</div>
        </div>
    )
}

function WatchClassroom({ classroomId }: { classroomId: string }) {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const now = useNow()
    const watch = useWatchClassroom(classroomId)
    const { disconnect } = watch
    const [finishing, setFinishing] = useState<FinishSessionDialogTarget | null>(null)
    const watching = watch.session !== null
        && (watch.status === 'connecting' || watch.status === 'connected' || watch.status === 'lost')
    const chat = useClassroomChat(classroomId, watching)

    // 022 FR-012: the watch page counts as a classroom.
    useClassroomPresence(watching)

    // The chat sees an ended session or a removed Admin role first (research R4, R5).
    let state: ScreenState = watch.status

    if (chat.status === 'forbidden') {
        state = 'accessLost'
    } else if (chat.status === 'ended') {
        state = 'ended'
    }

    const chatStopped = chat.status === 'forbidden' || chat.status === 'ended'

    useEffect(() => {
        if (chatStopped) {
            disconnect()
        }
    }, [chatStopped, disconnect])

    const leave = () => {
        disconnect()
        navigate(LIVE_CLASSES_PATH)
    }

    const session = watch.session
    const running = session ? runningTimeLabel(session.startedAt, now) : null
    const showsSession = state === 'connected' || state === 'connecting' || state === 'lost'

    return (
        <PageContainer>
            <header className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                <div className="min-w-0 space-y-1">
                    <p className="truncate text-sm text-slate-500">{session?.courseTitle ?? ' '}</p>
                    <h1 className="truncate text-xl font-semibold text-slate-900">{session?.sessionTitle ?? t('liveClasses.watch.connecting')}</h1>
                    <p className="flex flex-wrap items-center gap-2 text-sm">
                        {running && (
                            <span className="inline-flex items-center gap-1 font-medium text-red-700">
                                <span aria-hidden="true" className="size-2 rounded-full bg-red-600" />
                                {t(running.key, running.values)}
                            </span>
                        )}
                        <span className="inline-flex items-center gap-1 rounded-full bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-700">
                            <EyeOff aria-hidden="true" className="size-3" />
                            {t('liveClasses.watch.badge')}
                        </span>
                    </p>
                </div>

                <div className="flex shrink-0 items-center gap-2">
                    {session && showsSession && (
                        <button
                            type="button"
                            onClick={() => setFinishing({
                                courseId: session.courseId,
                                sessionId: session.sessionId,
                                courseTitle: session.courseTitle,
                                sessionTitle: session.sessionTitle,
                            })}
                            className="inline-flex items-center gap-2 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800"
                        >
                            <Square aria-hidden="true" className="size-4" />
                            {t('liveClasses.finish')}
                        </button>
                    )}
                    <button
                        type="button"
                        onClick={leave}
                        className="inline-flex items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                    >
                        <LogOut aria-hidden="true" className="size-4" />
                        {t('liveClasses.watch.leave')}
                    </button>
                </div>
            </header>

            {state === 'connecting' && <StateMessage message={t('liveClasses.watch.connecting')} />}

            {state === 'ended' && (
                <StateMessage message={t('liveClasses.watch.ended')}>
                    <BackLink />
                </StateMessage>
            )}

            {state === 'lost' && (
                <StateMessage message={t('liveClasses.watch.connectionLost')}>
                    <button
                        type="button"
                        onClick={watch.retry}
                        className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
                    >
                        {t('common.retry')}
                    </button>
                    <BackLink />
                </StateMessage>
            )}

            {(state === 'forbidden' || state === 'accessLost') && (
                <StateMessage message={t('liveClasses.watch.accessLost')}>
                    <BackLink />
                </StateMessage>
            )}

            {state === 'notFound' && (
                <StateMessage message={t('liveClasses.watch.notFound')}>
                    <BackLink />
                </StateMessage>
            )}

            {state === 'connected' && (
                <div className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_20rem]">
                    <div className="space-y-3">
                        {!watch.canPlayAudio && (
                            <button
                                type="button"
                                onClick={() => void watch.startAudio()}
                                className="inline-flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
                            >
                                <Volume2 aria-hidden="true" className="size-4" />
                                {t('liveClasses.watch.turnOnSound')}
                            </button>
                        )}
                        <ObserverStage tiles={watch.tiles} audio={watch.audio} />
                    </div>

                    <ObserverChat
                        messages={chat.messages}
                        isLoading={chat.status === 'loading'}
                        hasEarlier={chat.hasEarlier}
                        isLoadingEarlier={chat.isLoadingEarlier}
                        onLoadEarlier={() => void chat.loadEarlier()}
                    />
                </div>
            )}

            <FinishSessionDialog
                target={finishing}
                onClose={() => setFinishing(null)}
                onDone={() => {
                    disconnect()
                    navigate(LIVE_CLASSES_PATH)
                }}
            />
        </PageContainer>
    )
}

/**
 * The Admin's view-only screen (016 US3, contracts/admin-ui.md "View-only screen"): video, audio and chat
 * of a live session, hidden from everyone, with no publish or chat input controls.
 */
export default function WatchClassroomPage() {
    const { classroomId } = useParams<{ classroomId: string }>()

    if (!classroomId) {
        return null
    }

    // A new classroom starts from a clean state.
    return <WatchClassroom key={classroomId} classroomId={classroomId} />
}
