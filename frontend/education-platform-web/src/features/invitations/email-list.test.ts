import { describe, expect, it } from 'vitest'

import { parseEmailList } from './email-list'

describe('parseEmailList', () => {
    it('splits on newlines, commas, semicolons and spaces', () => {
        expect(parseEmailList('a@x.com\nb@x.com,c@x.com;d@x.com e@x.com\r\nf@x.com\tg@x.com'))
            .toEqual(['a@x.com', 'b@x.com', 'c@x.com', 'd@x.com', 'e@x.com', 'f@x.com', 'g@x.com'])
    })

    it('trims and drops empty entries', () => {
        expect(parseEmailList('  a@x.com ,, ;\n\n  b@x.com  ')).toEqual(['a@x.com', 'b@x.com'])
        expect(parseEmailList('')).toEqual([])
        expect(parseEmailList(' ,;\n ')).toEqual([])
    })

    it('removes duplicates ignoring case, keeping the first spelling', () => {
        expect(parseEmailList('Ana@X.com, ana@x.com\nANA@x.COM b@x.com')).toEqual(['Ana@X.com', 'b@x.com'])
    })

    it('keeps malformed entries for the server to judge', () => {
        expect(parseEmailList('not-an-email, a@')).toEqual(['not-an-email', 'a@'])
    })
})
