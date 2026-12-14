import { describe, expect, it } from 'vitest'

import { parseRecordingTime, parseStartTime } from './recording-time'

// 029 contracts/questions-ui.md "Student: ask form" item 2 and "Other screens".

describe('parseRecordingTime', () => {
    it.each([
        ['0:00', 0],
        ['1:30', 90],
        [' 12:40 ', 760],
        ['90:00', 5400],
        ['1:02:30', 3750],
    ])('reads %s', (text, seconds) => {
        expect(parseRecordingTime(text)).toBe(seconds)
    })

    it.each(['', '90', '1:5', '1:60', '1:60:00', '1:00:60', '-1:30', '1:30pm', '1:2:30', '1:00:00:00'])('refuses "%s"', text => {
        expect(parseRecordingTime(text)).toBeNull()
    })
})

describe('parseStartTime', () => {
    it.each([
        ['90', 600, 90],
        ['0', 600, 0],
        ['601', 600, 600],
        ['90', null, 0],
        [null, 600, 0],
        ['', 600, 0],
        ['-5', 600, 0],
        ['1.5', 600, 0],
        ['abc', 600, 0],
    ])('%s of %s is %s', (value, duration, expected) => {
        expect(parseStartTime(value, duration)).toBe(expected)
    })
})
