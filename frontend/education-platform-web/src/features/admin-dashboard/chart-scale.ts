const MAX_INTERVALS = 5

/** Round, whole-number axis values from 0 up to at least `max`, with a step of 1, 2 or 5 times a power of 10. */
export function axisTicks(max: number): number[] {
    const smallestStep = Math.max(1, max / MAX_INTERVALS)
    const power = 10 ** Math.floor(Math.log10(smallestStep))
    const step = [1, 2, 5, 10].map(factor => factor * power).find(candidate => candidate >= smallestStep) ?? 1
    const intervals = Math.max(1, Math.ceil(max / step))

    return Array.from({ length: intervals + 1 }, (_, index) => index * step)
}
