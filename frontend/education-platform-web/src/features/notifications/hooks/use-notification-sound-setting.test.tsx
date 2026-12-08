import { act, renderHook } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'

import { isNotificationSoundOn, NOTIFICATION_SOUND_KEY, useNotificationSoundSetting } from './use-notification-sound-setting'

// 022 data-model.md "Sound setting".

afterEach(() => {
    localStorage.clear()
})

describe('useNotificationSoundSetting', () => {
    it('is on by default', () => {
        const { result } = renderHook(() => useNotificationSoundSetting())

        expect(result.current[0]).toBe(true)
        expect(isNotificationSoundOn()).toBe(true)
    })

    it('writes the choice', () => {
        const { result } = renderHook(() => useNotificationSoundSetting())

        act(() => result.current[1](false))

        expect(result.current[0]).toBe(false)
        expect(localStorage.getItem(NOTIFICATION_SOUND_KEY)).toBe('off')

        act(() => result.current[1](true))
        expect(localStorage.getItem(NOTIFICATION_SOUND_KEY)).toBe('on')
    })

    it('follows another tab', () => {
        const { result } = renderHook(() => useNotificationSoundSetting())

        act(() => {
            localStorage.setItem(NOTIFICATION_SOUND_KEY, 'off')
            window.dispatchEvent(new StorageEvent('storage', { key: NOTIFICATION_SOUND_KEY, newValue: 'off' }))
        })

        expect(result.current[0]).toBe(false)
    })
})
