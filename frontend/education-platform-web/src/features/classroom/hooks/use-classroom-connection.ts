import { useCallback, useEffect, useReducer, useRef, useState } from 'react'

import { createClassroomHub, type ClassroomHub } from '../hub/classroom-hub'
import { classroomReducer, initialClassroomState } from '../hub/classroom-state'
import type { ScanStatus } from '../types'

export interface ClassroomConnectionOptions {
    /** Called for every scan result of a shared document, after the state has it. */
    onMaterialUpdated?: (materialId: string, scanStatus: ScanStatus) => void
}

/**
 * The classroom's hub connection (017 research R1, R8). It starts once `enabled` (the join succeeded),
 * folds every hub event into the reducer, reconnects on its own, and offers `retry()` once it gave up.
 * `stop()` ends it on purpose (Leave, another tab, removal), which is not reported as lost.
 */
export function useClassroomConnection(
    classroomId: string,
    enabled: boolean,
    isRecording = false,
    options: ClassroomConnectionOptions = {},
) {
    const [state, dispatch] = useReducer(classroomReducer, isRecording, initialClassroomState)
    const [attempt, setAttempt] = useState(0)
    const stoppingRef = useRef(false)
    const hubRef = useRef<ClassroomHub | null>(null)
    const optionsRef = useRef(options)

    useEffect(() => {
        optionsRef.current = options
    })

    useEffect(() => {
        if (!enabled) {
            return
        }

        const next = createClassroomHub(classroomId)
        const unsubscribe = [
            next.on('ChatHistoryReceived', messages => dispatch({ type: 'history', messages })),
            next.on('MessageReceived', message => dispatch({ type: 'message', message })),
            next.on('SharedMaterialUpdated', ({ materialId, scanStatus }) => {
                dispatch({ type: 'materialUpdated', materialId, scanStatus })
                optionsRef.current.onMaterialUpdated?.(materialId, scanStatus)
            }),
            next.on('ParticipantsUpdated', participants => dispatch({ type: 'participants', participants })),
            next.on('ParticipantJoined', participant => dispatch({ type: 'participantJoined', participant })),
            next.on('ParticipantLeft', participantId => dispatch({ type: 'participantLeft', participantId })),
            next.on('RaisedHandsUpdated', hands => dispatch({ type: 'raisedHands', hands })),
            next.on('MediaPermissionsUpdated', allowedIds => dispatch({ type: 'mediaPermissions', allowedIds })),
            // Sent only to the participant who was removed.
            next.on('ParticipantRemoved', () => dispatch({ type: 'removed' })),
            next.on('RecordingStateChanged', ({ isRecording: recording }) => dispatch({ type: 'recording', isRecording: recording })),
            next.on('ClassroomClosed', () => dispatch({ type: 'closed' })),
        ]

        let cancelled = false
        stoppingRef.current = false
        hubRef.current = next

        next.connection.onreconnecting(() => {
            if (!cancelled) dispatch({ type: 'connection', connection: 'reconnecting' })
        })
        next.connection.onreconnected(() => {
            if (!cancelled) dispatch({ type: 'connection', connection: 'connected' })
        })
        next.connection.onclose(() => {
            if (!cancelled && !stoppingRef.current) dispatch({ type: 'connection', connection: 'lost' })
        })

        dispatch({ type: 'connection', connection: 'connecting' })

        next.start()
            .then(() => {
                if (!cancelled) dispatch({ type: 'connection', connection: 'connected' })
            })
            .catch(() => {
                if (!cancelled && !stoppingRef.current) dispatch({ type: 'connection', connection: 'lost' })
            })

        return () => {
            cancelled = true
            unsubscribe.forEach(off => off())
            void next.stop()

            if (hubRef.current === next) {
                hubRef.current = null
            }
        }
    }, [classroomId, enabled, attempt])

    const retry = useCallback(() => setAttempt(current => current + 1), [])

    const stop = useCallback(() => {
        stoppingRef.current = true
        void hubRef.current?.stop()
    }, [])

    /** The live connection for sending, or null while there is none. Read it in event handlers only. */
    const getHub = useCallback((): ClassroomHub | null => hubRef.current, [])

    return { state, getHub, retry, stop }
}
