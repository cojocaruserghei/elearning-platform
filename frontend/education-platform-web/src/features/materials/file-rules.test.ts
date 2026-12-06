import { describe, expect, it } from 'vitest'

import { ApiError } from '../../lib/api-client'
import { checkFile, fileExtension, isAbort, MAX_FILE_BYTES, uploadErrorFrom } from './file-rules'

describe('checkFile', () => {
    it.each(['notes.pdf', 'Slides.PPTX', 'photo.jpeg', 'anim.gif', 'image.webp', 'old.doc'])('accepts %s', name => {
        expect(checkFile({ name, size: 100 })).toBeNull()
    })

    it.each(['report.pdf.exe', 'script.svg', 'macros.docm', 'archive.zip', 'noextension'])('refuses the type of %s', name => {
        expect(checkFile({ name, size: 100 })).toEqual({ key: 'type' })
    })

    it('refuses a file over 25 MB and accepts exactly 25 MB', () => {
        expect(checkFile({ name: 'big.pdf', size: MAX_FILE_BYTES + 1 })).toEqual({ key: 'tooLarge' })
        expect(checkFile({ name: 'big.pdf', size: MAX_FILE_BYTES })).toBeNull()
    })

    it('refuses an empty file', () => {
        expect(checkFile({ name: 'empty.pdf', size: 0 })).toEqual({ key: 'content' })
    })
})

describe('fileExtension', () => {
    it('takes only the last extension, lower-case', () => {
        expect(fileExtension('a.PDF')).toBe('pdf')
        expect(fileExtension('a.pdf.exe')).toBe('exe')
        expect(fileExtension('trailing.')).toBeNull()
    })
})

describe('uploadErrorFrom', () => {
    const problem = (status: number, body?: unknown) => new ApiError('failed', status, body)

    it.each([
        [problem(400, { error: 'TooLarge' }), { key: 'tooLarge' }],
        [problem(413), { key: 'tooLarge' }],
        [problem(400, { error: 'ExtensionNotAllowed' }), { key: 'type' }],
        [problem(400, { error: 'ContentMismatch' }), { key: 'content' }],
        [problem(400, { error: 'EmptyFile' }), { key: 'content' }],
        [problem(409, { error: 'QuotaExceeded', remainingBytes: 1234 }), { key: 'quota', remainingBytes: 1234 }],
        [problem(409, { error: 'CourseArchived' }), { key: 'archived' }],
        [problem(500), { key: 'generic' }],
        [new TypeError('offline'), { key: 'network' }],
    ])('maps %o', (error, expected) => {
        expect(uploadErrorFrom(error)).toEqual(expected)
    })

    it('recognises a cancelled upload', () => {
        expect(isAbort(new DOMException('cancelled', 'AbortError'))).toBe(true)
        expect(isAbort(new TypeError('x'))).toBe(false)
    })
})
