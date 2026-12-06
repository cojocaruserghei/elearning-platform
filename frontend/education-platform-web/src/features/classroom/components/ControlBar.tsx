import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Hand, LogOut, MessageSquare, Mic, MicOff, MonitorUp, Users, Video, VideoOff } from 'lucide-react'

interface ControlBarProps {
    canPublish: boolean
    cameraOn: boolean
    microphoneOn: boolean
    screenOn: boolean
    onToggleCamera: () => void
    onToggleMicrophone: () => void
    onToggleScreenShare: () => void
    /** Students only. */
    showRaiseHand: boolean
    handRaised: boolean
    onToggleHand: () => void
    /** Narrow screens: the chat and participants open as drawers. */
    onToggleChat: () => void
    showParticipantsToggle: boolean
    onToggleParticipants: () => void
    onLeave: () => void
}

interface ControlButtonProps {
    label: string
    pressed?: boolean
    disabled?: boolean
    danger?: boolean
    className?: string
    onClick: () => void
    children: ReactNode
}

function ControlButton({ label, pressed, disabled, danger, className = '', onClick, children }: ControlButtonProps) {
    const tone = danger
        ? 'bg-red-600 text-white hover:bg-red-700'
        : pressed === false
            ? 'bg-slate-700 text-white hover:bg-slate-600'
            : 'bg-slate-100 text-slate-900 hover:bg-white'

    return (
        <button
            type="button"
            title={label}
            aria-label={label}
            aria-pressed={pressed}
            disabled={disabled}
            onClick={onClick}
            className={`inline-flex size-11 items-center justify-center rounded-full focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-400 disabled:cursor-not-allowed disabled:opacity-40 ${tone} ${className}`}
        >
            {children}
        </button>
    )
}

/** Camera, microphone, screen share, hand, drawers and Leave (017 contracts/classroom-ui.md "Control bar"). */
export function ControlBar(props: ControlBarProps) {
    const { t } = useTranslation()
    const icon = 'size-5'

    return (
        <div className="rounded-xl bg-slate-900 p-3">
            <div role="toolbar" aria-label={t('classroom.controls.label')} className="flex flex-wrap items-center justify-center gap-2">
                <ControlButton
                    label={props.cameraOn ? t('classroom.controls.cameraOff') : t('classroom.controls.cameraOn')}
                    pressed={props.cameraOn}
                    disabled={!props.canPublish}
                    onClick={props.onToggleCamera}
                >
                    {props.cameraOn ? <Video aria-hidden="true" className={icon} /> : <VideoOff aria-hidden="true" className={icon} />}
                </ControlButton>
                <ControlButton
                    label={props.microphoneOn ? t('classroom.controls.microphoneOff') : t('classroom.controls.microphoneOn')}
                    pressed={props.microphoneOn}
                    disabled={!props.canPublish}
                    onClick={props.onToggleMicrophone}
                >
                    {props.microphoneOn ? <Mic aria-hidden="true" className={icon} /> : <MicOff aria-hidden="true" className={icon} />}
                </ControlButton>
                <ControlButton
                    label={props.screenOn ? t('classroom.controls.stopScreenShare') : t('classroom.controls.screenShare')}
                    pressed={props.screenOn}
                    disabled={!props.canPublish}
                    // Phones can't share their screen.
                    className="hidden sm:inline-flex"
                    onClick={props.onToggleScreenShare}
                >
                    <MonitorUp aria-hidden="true" className={icon} />
                </ControlButton>

                {props.showRaiseHand && (
                    <ControlButton
                        label={props.handRaised ? t('classroom.controls.lowerHand') : t('classroom.controls.raiseHand')}
                        pressed={props.handRaised}
                        onClick={props.onToggleHand}
                    >
                        <Hand aria-hidden="true" className={icon} />
                    </ControlButton>
                )}

                <ControlButton label={t('classroom.controls.chat')} className="lg:hidden" onClick={props.onToggleChat}>
                    <MessageSquare aria-hidden="true" className={icon} />
                </ControlButton>

                {props.showParticipantsToggle && (
                    <ControlButton label={t('classroom.controls.participants')} className="lg:hidden" onClick={props.onToggleParticipants}>
                        <Users aria-hidden="true" className={icon} />
                    </ControlButton>
                )}

                <ControlButton label={t('classroom.controls.leave')} danger onClick={props.onLeave}>
                    <LogOut aria-hidden="true" className={icon} />
                </ControlButton>
            </div>

            {!props.canPublish && (
                <p className="mt-2 text-center text-xs text-slate-300">{t('classroom.controls.askTeacher')}</p>
            )}
        </div>
    )
}
