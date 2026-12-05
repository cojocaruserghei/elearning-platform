import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useEffect, useState } from 'react'

import { invitationKeys, invitationsApi } from '../api/invitations-api'

const SEARCH_DELAY_MS = 300

/** The search must be 3–256 characters after trimming (contract, Student search). */
export const MIN_STUDENT_SEARCH_LENGTH = 3

/**
 * Students matching `search`, asked for 300 ms after the last keystroke and only from 3 characters
 * (008 US1, FR-014).
 */
export function useStudentSearch(search: string) {
    const [debounced, setDebounced] = useState(search.trim())

    useEffect(() => {
        const timer = window.setTimeout(() => setDebounced(search.trim()), SEARCH_DELAY_MS)
        return () => window.clearTimeout(timer)
    }, [search])

    const enabled = debounced.length >= MIN_STUDENT_SEARCH_LENGTH

    const query = useQuery({
        queryKey: invitationKeys.studentSearch(debounced),
        queryFn: () => invitationsApi.searchStudents(debounced),
        enabled,
        placeholderData: keepPreviousData,
    })

    return { ...query, enabled }
}
