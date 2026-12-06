import { ACCEPT, checkFile, MAX_FILE_BYTES } from '../materials/file-rules'

/** The 012 types and the 25 MB limit, checked before an upload starts (017 FR-013). */
export const SHARE_ACCEPT = ACCEPT
export const SHARE_MAX_BYTES = MAX_FILE_BYTES

export type ShareFileProblem = 'type' | 'tooLarge' | 'empty'

export function checkShareFile(file: Pick<File, 'name' | 'size'>): ShareFileProblem | null {
    const problem = checkFile(file)

    if (!problem) return null
    if (problem.key === 'type') return 'type'
    if (problem.key === 'tooLarge') return 'tooLarge'

    return 'empty'
}
