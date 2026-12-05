/**
 * Splits pasted addresses (data-model.md `InviteFormValues.emailsText`) on newlines, commas,
 * semicolons and spaces, trims them, drops empty entries and removes duplicates ignoring case. The
 * first spelling of a duplicate is kept. The server decides which addresses are valid.
 */
export function parseEmailList(text: string): string[] {
    const seen = new Set<string>()
    const result: string[] = []

    for (const part of text.split(/[\s,;]+/)) {
        const email = part.trim()
        const key = email.toLowerCase()

        if (email && !seen.has(key)) {
            seen.add(key)
            result.push(email)
        }
    }

    return result
}
