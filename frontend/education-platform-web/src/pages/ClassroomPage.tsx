import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Navigate, useNavigate, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { Square, Users, Volume2, X } from 'lucide-react'

import { PageContainer } from '../components/ui/PageContainer'
import { useToast } from '../components/ui/Toast'
import { useCurrentUser } from '../features/auth/hooks/use-current-user'
import { classroomApi, classroomQueryKeys } from '../features/classroom/api/classroom-api'
import { ChatPanel } from '../features/classroom/components/ChatPanel'
import { ClassroomStatus, type ClassroomStatusKind } from '../features/classroom/components/ClassroomStatus'
import { ControlBar } from '../features/classroom/components/ControlBar'
import { ParticipantList } from '../features/classroom/components/ParticipantList'
import { PreJoin } from '../features/classroom/components/PreJoin'
import { RecBadge } from '../features/classroom/components/RecBadge'
import { ShareDocumentDialog } from '../features/classroom/components/ShareDocumentDialog'
import { VideoGrid } from '../features/classroom/components/VideoGrid'
import { livekitIdentityOf } from '../features/classroom/device-problems'
import { useClassroomConnection } from '../features/classroom/hooks/use-classroom-connection'
import type { DeviceChoice } from '../features/classroom/hooks/use-device-preview'
import { useLivekitRoom } from '../features/classroom/hooks/use-livekit-room'
import { hubErrorMessage } from '../features/classroom/hub/classroom-hub'
import { joinFailureOf, type JoinFailure } from '../features/classroom/join-errors'
import type { ClassroomChatMessage, ClassroomDetails, JoinClassroomResponse } from '../features/classroom/types'
import { FinishSessionDialog, type FinishSessionDialogTarget } from '../features/live-classes/components/FinishSessionDialog'
import { useClassroomPresence } from '../features/notifications/realtime/classroom-presence'
import { runningTimeLabel, useNow } from '../features/live-classes/running-time'

interface RoomProps {
    details: ClassroomDetails
    join: JoinClassroomResponse
    devices: DeviceChoice
    currentUserId: string | null
    /** Joins again with a fresh pass: Retry and "Use this tab". */
    onRejoin: () => void
}

/** The live room once the join call succeeded (017 contracts/classroom-ui.md "In the room"). */
function ClassroomRoom({ details, join, devices, currentUserId, onRejoin }: RoomProps) {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const { showToast } = useToast()
    const now = useNow()
    const room = useLivekitRoom(join, devices)
    const messagesRef = useRef<ClassroomChatMessage[]>([])
    const [finishing, setFinishing] = useState<FinishSessionDialogTarget | null>(null)
    const [sharing, setSharing] = useState(false)
    const [drawer, setDrawer] = useState<'chat' | 'participants' | null>(null)
    const leftRef = useRef(false)

    const onMaterialUpdated = useCallback((materialId: string, scanStatus: string) => {
        if (scanStatus !== 'Infected') return

        const message = messagesRef.current.find(item => item.sharedMaterial?.id === materialId)

        // Tell the teacher who shared it (US3 acceptance scenarios).
        if (message && message.senderId === currentUserId) {
            showToast(t('classroom.share.rejected', { name: message.sharedMaterial?.fileName ?? '' }))
        }
    }, [currentUserId, showToast, t])

    const hub = useClassroomConnection(details.id, true, details.isRecording, { onMaterialUpdated })
    const { state, getHub, stop: stopHub } = hub
    const { disconnect } = room

    useEffect(() => {
        messagesRef.current = state.messages
    }, [state.messages])

    // The first reason wins: removal, then end, then another tab, then a lost connection.
    let kind: ClassroomStatusKind | null = null

    if (state.removed || room.status === 'removed') kind = 'removed'
    else if (state.closed || room.status === 'ended') kind = 'ended'
    else if (room.status === 'otherTab') kind = 'otherTab'
    else if (room.status === 'lost' || state.connection === 'lost') kind = 'lost'

    const stopped = kind !== null

    // Both connections end together (research R8): LiveKit and the hub never outlive each other.
    useEffect(() => {
        if (stopped) {
            disconnect()
            stopHub()
        }
    }, [stopped, disconnect, stopHub])

    const leave = () => {
        leftRef.current = true
        disconnect()
        stopHub()
        navigate(`/courses/${details.courseId}`)
    }

    const send = async (content: string): Promise<string | null> => {
        const connection = getHub()

        if (!connection) return t('classroom.chat.notConnected')

        try {
            await connection.sendMessage(content)
            return null
        } catch (error) {
            return hubErrorMessage(error) ?? t('classroom.chat.failed')
        }
    }

    const handRaised = currentUserId !== null && state.raisedHands.some(hand => hand.userId === currentUserId)

    const toggleHand = async () => {
        const connection = getHub()

        if (!connection) return

        try {
            await (handRaised ? connection.lowerHand() : connection.raiseHand())
        } catch (error) {
            showToast(hubErrorMessage(error) ?? t('classroom.participants.failed'))
        }
    }

    const publishingIds = useMemo(() => {
        const identities = new Set(room.tiles
            .filter(tile => !tile.isLocal && (tile.track !== null || !tile.microphoneMuted))
            .map(tile => tile.identity))

        return new Set(state.participants
            .filter(participant => identities.has(livekitIdentityOf(participant.userId)))
            .map(participant => participant.userId))
    }, [room.tiles, state.participants])

    const running = runningTimeLabel(details.createdAt, now)
    const reconnecting = room.status === 'reconnecting' || state.connection === 'reconnecting'
    const isModerator = join.isModerator
    const side = (panel: 'chat' | 'participants') =>
        drawer === panel ? 'fixed inset-0 z-40 flex flex-col bg-white p-3 lg:static lg:z-auto lg:p-0' : 'hidden lg:flex lg:flex-col'

    return (
        <PageContainer>
            <header className="mb-4 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                <div className="min-w-0 space-y-1">
                    <p className="truncate text-sm text-slate-500">{details.courseTitle}</p>
                    <h1 className="truncate text-xl font-semibold text-slate-900">{details.sessionTitle}</h1>
                    <p className="flex flex-wrap items-center gap-2 text-sm text-slate-600">
                        <span className="inline-flex items-center gap-1 font-medium text-red-700">
                            <span aria-hidden="true" className="size-2 rounded-full bg-red-600" />
                            {t(running.key, running.values)}
                        </span>
                        <RecBadge isRecording={state.isRecording} />
                        <span className="inline-flex items-center gap-1">
                            <Users aria-hidden="true" className="size-4" />
                            {t('classroom.header.participants', { count: state.participants.length })}
                        </span>
                    </p>
                </div>

                {details.isCourseTeacher && !stopped && (
                    <button
                        type="button"
                        onClick={() => setFinishing({
                            courseId: details.courseId,
                            sessionId: details.courseSessionId,
                            courseTitle: details.courseTitle,
                            sessionTitle: details.sessionTitle,
                        })}
                        className="inline-flex shrink-0 items-center gap-2 self-start rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800"
                    >
                        <Square aria-hidden="true" className="size-4" />
                        {t('liveClasses.finish')}
                    </button>
                )}
            </header>

            {kind ? (
                <ClassroomStatus
                    kind={kind}
                    courseId={details.courseId}
                    onRetry={onRejoin}
                    onUseThisTab={onRejoin}
                />
            ) : (
                <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
                    <div className="space-y-3">
                        {(room.status === 'connecting' || reconnecting) && (
                            <p role="status" className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-900">
                                {reconnecting ? t('classroom.states.reconnecting') : t('classroom.states.connecting')}
                            </p>
                        )}

                        {!room.canPlayAudio && (
                            <button
                                type="button"
                                onClick={() => void room.startAudio()}
                                className="inline-flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
                            >
                                <Volume2 aria-hidden="true" className="size-4" />
                                {t('classroom.controls.turnOnSound')}
                            </button>
                        )}

                        <VideoGrid tiles={room.tiles} audio={room.audio} />

                        <ControlBar
                            canPublish={room.canPublish}
                            cameraOn={room.cameraOn}
                            microphoneOn={room.microphoneOn}
                            screenOn={room.screenOn}
                            onToggleCamera={() => void room.toggleCamera()}
                            onToggleMicrophone={() => void room.toggleMicrophone()}
                            onToggleScreenShare={() => void room.toggleScreenShare()}
                            showRaiseHand={!isModerator}
                            handRaised={handRaised}
                            onToggleHand={() => void toggleHand()}
                            onToggleChat={() => setDrawer(drawer === 'chat' ? null : 'chat')}
                            showParticipantsToggle={isModerator}
                            onToggleParticipants={() => setDrawer(drawer === 'participants' ? null : 'participants')}
                            onLeave={leave}
                        />
                    </div>

                    <div className="flex min-h-0 flex-col gap-4 lg:h-[calc(100vh-12rem)]">
                        {isModerator && (
                            <div className={side('participants')}>
                                <DrawerClose visible={drawer === 'participants'} onClose={() => setDrawer(null)} />
                                <ParticipantList
                                    participants={state.participants}
                                    raisedHands={state.raisedHands}
                                    allowedIds={state.allowedIds}
                                    publishingIds={publishingIds}
                                    currentUserId={currentUserId}
                                    getHub={getHub}
                                />
                            </div>
                        )}
                        <div className={`${side('chat')} min-h-0 flex-1`}>
                            <DrawerClose visible={drawer === 'chat'} onClose={() => setDrawer(null)} />
                            <ChatPanel
                                courseId={details.courseId}
                                messages={state.messages}
                                currentUserId={currentUserId}
                                readOnly={state.closed}
                                onSend={send}
                                onShare={details.isCourseTeacher ? () => setSharing(true) : undefined}
                            />
                        </div>
                    </div>
                </div>
            )}

            {details.isCourseTeacher && (
                <ShareDocumentDialog open={sharing} courseId={details.courseId} getHub={getHub} onClose={() => setSharing(false)} />
            )}

            <FinishSessionDialog
                target={finishing}
                onClose={() => setFinishing(null)}
                onDone={() => {
                    // "Already ended" from a second tab is fine too (FR-007).
                    leftRef.current = true
                    disconnect()
                    stopHub()
                    navigate(`/courses/${details.courseId}`)
                }}
            />
        </PageContainer>
    )
}

function DrawerClose({ visible, onClose }: { visible: boolean, onClose: () => void }) {
    const { t } = useTranslation()

    if (!visible) return null

    return (
        <button
            type="button"
            onClick={onClose}
            aria-label={t('classroom.controls.closePanel')}
            className="mb-2 self-end rounded-full p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
        >
            <X aria-hidden="true" className="size-5" />
        </button>
    )
}

type Phase =
    | { kind: 'prejoin' }
    | { kind: 'joining', devices: DeviceChoice }
    | { kind: 'room', devices: DeviceChoice, join: JoinClassroomResponse, attempt: number }
    | { kind: 'failed', failure: JoinFailure, devices: DeviceChoice }

const STATUS_OF_FAILURE: Record<JoinFailure, ClassroomStatusKind> = {
    noAccess: 'noAccess',
    removed: 'removed',
    notFound: 'notFound',
    ended: 'ended',
    lost: 'lost',
}

function Classroom({ classroomId }: { classroomId: string }) {
    const currentUser = useCurrentUser()
    const [phase, setPhase] = useState<Phase>({ kind: 'prejoin' })
    const attemptRef = useRef(0)
    const details = useQuery({
        queryKey: classroomQueryKeys.detail(classroomId),
        queryFn: () => classroomApi.getClassroom(classroomId),
        retry: false,
        staleTime: Infinity,
    })

    // 022 FR-012: while in the room, notifications make no toast or sound in any tab.
    useClassroomPresence(phase.kind === 'room')

    // Every attempt asks for a fresh pass; an old one is never reused (research R8).
    const enter = useCallback(async (devices: DeviceChoice) => {
        setPhase({ kind: 'joining', devices })

        try {
            const join = await classroomApi.joinClassroom(classroomId)
            attemptRef.current += 1
            setPhase({ kind: 'room', devices, join, attempt: attemptRef.current })
        } catch (error) {
            setPhase({ kind: 'failed', failure: joinFailureOf(error), devices })
        }
    }, [classroomId])

    if (details.isPending) {
        return <PageContainer><ClassroomStatus kind="loading" /></PageContainer>
    }

    if (details.isError) {
        const failure = joinFailureOf(details.error)

        return (
            <PageContainer>
                <ClassroomStatus kind={STATUS_OF_FAILURE[failure]} onRetry={() => void details.refetch()} />
            </PageContainer>
        )
    }

    const classroom = details.data

    // Admins who don't teach the course watch hidden instead (016; contracts/classroom-ui.md Routes).
    if (classroom.isModerator && !classroom.isCourseTeacher) {
        return <Navigate to={`/live-classes/${classroomId}/watch`} replace />
    }

    if (classroom.classroomStatus === 'Closed') {
        return <PageContainer><ClassroomStatus kind="ended" courseId={classroom.courseId} /></PageContainer>
    }

    if (phase.kind === 'room') {
        return (
            <ClassroomRoom
                key={phase.attempt}
                details={classroom}
                join={phase.join}
                devices={phase.devices}
                currentUserId={currentUser.data?.id ?? null}
                onRejoin={() => void enter(phase.devices)}
            />
        )
    }

    if (phase.kind === 'failed') {
        return (
            <PageContainer>
                <ClassroomStatus
                    kind={STATUS_OF_FAILURE[phase.failure]}
                    courseId={classroom.courseId}
                    onRetry={() => void enter(phase.devices)}
                />
            </PageContainer>
        )
    }

    return (
        <PageContainer>
            <header className="mb-4 space-y-1">
                <p className="truncate text-sm text-slate-500">{classroom.courseTitle}</p>
                <h1 className="truncate text-xl font-semibold text-slate-900">{classroom.sessionTitle}</h1>
            </header>
            <PreJoin
                canPublish={classroom.isModerator}
                isEntering={phase.kind === 'joining'}
                onEnter={devices => void enter(devices)}
            />
        </PageContainer>
    )
}

/** The live classroom (017): pre-join, then video, chat, documents and moderation. */
export default function ClassroomPage() {
    const { classroomId } = useParams<{ classroomId: string }>()

    if (!classroomId) {
        return null
    }

    return <Classroom key={classroomId} classroomId={classroomId} />
}
