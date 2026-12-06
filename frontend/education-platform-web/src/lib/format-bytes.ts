const UNITS: Record<string, readonly string[]> = {
    en: ['B', 'KB', 'MB', 'GB'],
    ro: ['B', 'KB', 'MB', 'GB'],
    ru: ['Б', 'КБ', 'МБ', 'ГБ'],
}

const STEP = 1024

/**
 * A byte count for people: "1.5 MB", "1,5 MB" (ro), "1,5 МБ" (ru). Binary steps of 1024, one decimal
 * below 10 and none above (012 contracts/course-content-ui.md, Translations).
 */
export function formatBytes(bytes: number, language: string): string {
    const units = UNITS[language.split('-')[0] ?? 'en'] ?? UNITS.en!
    let value = Math.max(0, bytes)
    let unit = 0

    while (value >= STEP && unit < units.length - 1) {
        value /= STEP
        unit += 1
    }

    // 1,023.99 MB would round to "1,024 MB"; show it as "1 GB" instead.
    if (Math.round(value) >= STEP && unit < units.length - 1) {
        value /= STEP
        unit += 1
    }

    const digits = unit === 0 || value >= 10 ? 0 : 1
    const number = new Intl.NumberFormat(language, { maximumFractionDigits: digits }).format(value)

    return `${number}\u00a0${units[unit]}`
}
