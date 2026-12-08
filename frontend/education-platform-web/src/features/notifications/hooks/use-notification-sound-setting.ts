import { useCallback, useSyncExternalStore } from 'react'

/** 022 data-model.md "Sound setting": per browser, `on` or `off`; missing means on (FR-011). */
export const NOTIFICATION_SOUND_KEY = 'edu-notification-sound'

const CHANGE_EVENT = 'edu-notification-sound-change'

export function isNotificationSoundOn(): boolean {
    try {
        return localStorage.getItem(NOTIFICATION_SOUND_KEY) !== 'off'
    } catch {
        return true
    }
}

function subscribe(onChange: () => void): () => void {
    // `storage` fires in the other tabs; the custom event in this one.
    const onStorage = (event: StorageEvent) => {
        if (event.key === null || event.key === NOTIFICATION_SOUND_KEY) {
            onChange()
        }
    }

    window.addEventListener('storage', onStorage)
    window.addEventListener(CHANGE_EVENT, onChange)

    return () => {
        window.removeEventListener('storage', onStorage)
        window.removeEventListener(CHANGE_EVENT, onChange)
    }
}

/** The switch's state, kept in step with the other tabs. */
export function useNotificationSoundSetting(): [boolean, (on: boolean) => void] {
    const on = useSyncExternalStore(subscribe, isNotificationSoundOn, () => true)

    const setOn = useCallback((value: boolean) => {
        try {
            localStorage.setItem(NOTIFICATION_SOUND_KEY, value ? 'on' : 'off')
        } catch {
            // Storage blocked: the switch can't be remembered.
        }

        window.dispatchEvent(new Event(CHANGE_EVENT))
    }, [])

    return [on, setOn]
}
