/** Upper-case first letters of the first two words, or "?" for an empty name. */
export function initialsOf(name: string): string {
    const letters = name
        .trim()
        .split(/\s+/)
        .filter(Boolean)
        .slice(0, 2)
        .map((word) => Array.from(word)[0]?.toUpperCase() ?? '')
        .join('')

    return letters || '?'
}
