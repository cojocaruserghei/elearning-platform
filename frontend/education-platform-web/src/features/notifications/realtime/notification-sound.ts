/**
 * 022 research R7: a short two-note chime made with Web Audio, so no sound file ships. Browsers allow
 * sound only after the user interacted with the page, so the one `AudioContext` is created on the
 * first `pointerdown` or `keydown`. Until then, or when Web Audio is missing, the chime is skipped.
 */

type AudioContextConstructor = new () => AudioContext

let context: AudioContext | null = null
let unlockInstalled = false

function audioContextConstructor(): AudioContextConstructor | null {
    if (typeof window === 'undefined') {
        return null
    }

    const withPrefix = window as unknown as { AudioContext?: AudioContextConstructor, webkitAudioContext?: AudioContextConstructor }

    return withPrefix.AudioContext ?? withPrefix.webkitAudioContext ?? null
}

/** Creates and resumes the context on the first gesture. Safe to call more than once. */
export function installSoundUnlock(): void {
    if (unlockInstalled || typeof window === 'undefined') {
        return
    }

    unlockInstalled = true

    const unlock = () => {
        window.removeEventListener('pointerdown', unlock, true)
        window.removeEventListener('keydown', unlock, true)

        const Constructor = audioContextConstructor()
        if (!Constructor) {
            return
        }

        try {
            context ??= new Constructor()
            void context.resume().catch(() => undefined)
        } catch {
            context = null
        }
    }

    window.addEventListener('pointerdown', unlock, true)
    window.addEventListener('keydown', unlock, true)
}

/** Plays the chime (about 300 ms, low volume). Returns false when it could not play. */
export function playChime(): boolean {
    if (!context || context.state !== 'running') {
        return false
    }

    try {
        const start = context.currentTime
        note(context, 880, start, 0.16)
        note(context, 1318.5, start + 0.12, 0.18)
        return true
    } catch {
        return false
    }
}

function note(audio: AudioContext, frequency: number, at: number, length: number): void {
    const oscillator = audio.createOscillator()
    const gain = audio.createGain()

    oscillator.type = 'sine'
    oscillator.frequency.setValueAtTime(frequency, at)
    gain.gain.setValueAtTime(0.0001, at)
    gain.gain.exponentialRampToValueAtTime(0.08, at + 0.02)
    gain.gain.exponentialRampToValueAtTime(0.0001, at + length)

    oscillator.connect(gain)
    gain.connect(audio.destination)
    oscillator.start(at)
    oscillator.stop(at + length + 0.02)
}
