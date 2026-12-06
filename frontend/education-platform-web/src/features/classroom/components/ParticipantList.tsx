import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Hand, Mic, UserMinus } from 'lucide-react'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { hubErrorMessage, type ClassroomHub } from '../hub/classroom-hub'
import type { ClassroomParticipant, RaisedHand } from '../types'

interface ParticipantListProps {
    participants: ClassroomParticipant[]
    raisedHands: RaisedHand[]
    allowedIds: string[]
    /** User ids (hub form) of people publishing camera, microphone or screen right now. */
    publishingIds: Set<string>
    currentUserId: string | null
    getHub: () => ClassroomHub | null
}

/**
 * The moderator's participant list (017 FR-018, contracts/classroom-ui.md "Participants panel"): name,
 * raised hand and publishing state, with Allow/Stop, Lower hand and Remove. Admin observers never join
 * the hub, so they are not listed. A failed call shows the hub's message in a toast.
 */
export function ParticipantList({ participants, raisedHands, allowedIds, publishingIds, currentUserId, getHub }: ParticipantListProps) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const [removing, setRemoving] = useState<ClassroomParticipant | null>(null)
    const [busyId, setBusyId] = useState<string | null>(null)
    const handOf = new Map(raisedHands.map(hand => [hand.userId, hand]))
    const others = participants
        .filter(participant => participant.userId !== currentUserId)
        // Raised hands first, in the order they were raised.
        .sort((a, b) => {
            const handA = handOf.get(a.userId)?.raisedAt ?? '~'
            const handB = handOf.get(b.userId)?.raisedAt ?? '~'

            return handA.localeCompare(handB) || a.displayName.localeCompare(b.displayName)
        })

    const run = async (userId: string, action: (hub: ClassroomHub) => Promise<void>) => {
        const hub = getHub()

        if (!hub) {
            showToast(t('classroom.participants.failed'))
            return
        }

        setBusyId(userId)

        try {
            await action(hub)
        } catch (error) {
            showToast(hubErrorMessage(error) ?? t('classroom.participants.failed'))
        } finally {
            setBusyId(null)
        }
    }

    const action = 'rounded-md px-2 py-1 text-xs font-medium disabled:opacity-50'

    return (
        <section aria-labelledby="participants-title" className="rounded-xl border border-slate-200 bg-white">
            <h2 id="participants-title" className="border-b border-slate-200 px-4 py-2 text-sm font-semibold text-slate-900">
                {t('classroom.participants.title', { count: participants.length })}
            </h2>

            {others.length === 0 ? (
                <p className="px-4 py-3 text-sm text-slate-500">{t('classroom.participants.empty')}</p>
            ) : (
                <ul className="max-h-96 divide-y divide-slate-100 overflow-y-auto">
                    {others.map(participant => {
                        const allowed = allowedIds.includes(participant.userId)
                        const hand = handOf.has(participant.userId)
                        const busy = busyId === participant.userId

                        return (
                            <li key={participant.userId} className="space-y-1 px-4 py-2">
                                <p className="flex items-center gap-2 text-sm">
                                    <span className="min-w-0 flex-1 truncate font-medium text-slate-900">{participant.displayName}</span>
                                    {hand && <Hand role="img" aria-label={t('classroom.participants.handRaised')} className="size-4 text-amber-600" />}
                                    {publishingIds.has(participant.userId) && (
                                        <Mic role="img" aria-label={t('classroom.participants.publishing')} className="size-4 text-emerald-600" />
                                    )}
                                </p>
                                <div className="flex flex-wrap gap-1">
                                    <button
                                        type="button"
                                        disabled={busy}
                                        onClick={() => void run(participant.userId, hub => allowed ? hub.revokeMedia(participant.userId) : hub.allowMedia(participant.userId))}
                                        aria-label={t(allowed ? 'classroom.participants.stopFor' : 'classroom.participants.allowFor', { name: participant.displayName })}
                                        className={`${action} ${allowed ? 'bg-slate-100 text-slate-800 hover:bg-slate-200' : 'bg-emerald-50 text-emerald-800 hover:bg-emerald-100'}`}
                                    >
                                        {allowed ? t('classroom.participants.stop') : t('classroom.participants.allow')}
                                    </button>
                                    {hand && (
                                        <button
                                            type="button"
                                            disabled={busy}
                                            onClick={() => void run(participant.userId, hub => hub.lowerParticipantHand(participant.userId))}
                                            aria-label={t('classroom.participants.lowerHandFor', { name: participant.displayName })}
                                            className={`${action} bg-amber-50 text-amber-900 hover:bg-amber-100`}
                                        >
                                            {t('classroom.participants.lowerHand')}
                                        </button>
                                    )}
                                    <button
                                        type="button"
                                        disabled={busy}
                                        onClick={() => setRemoving(participant)}
                                        aria-label={t('classroom.participants.removeFor', { name: participant.displayName })}
                                        className={`${action} inline-flex items-center gap-1 text-red-700 hover:bg-red-50`}
                                    >
                                        <UserMinus aria-hidden="true" className="size-3" />
                                        {t('classroom.participants.remove')}
                                    </button>
                                </div>
                            </li>
                        )
                    })}
                </ul>
            )}

            <ConfirmDialog
                open={removing !== null}
                title={t('classroom.participants.removeTitle')}
                message={removing ? t('classroom.participants.removeMessage', { name: removing.displayName }) : null}
                confirmLabel={t('classroom.participants.remove')}
                destructive
                pending={removing !== null && busyId === removing.userId}
                onCancel={() => setRemoving(null)}
                onConfirm={() => {
                    const target = removing

                    if (!target) return

                    void run(target.userId, hub => hub.removeParticipant(target.userId)).then(() => setRemoving(null))
                }}
            />
        </section>
    )
}
