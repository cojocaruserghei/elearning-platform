import { useTranslation } from 'react-i18next'

interface CharacterCounterProps {
    id?: string
    length: number
    limit: number
}

/** Shows "length / limit", red past the limit (007 FR-004). */
export function CharacterCounter({ id, length, limit }: CharacterCounterProps) {
    const { t } = useTranslation()
    const over = length > limit

    return (
        <p
            id={id}
            aria-live={over ? 'polite' : 'off'}
            className={`text-xs tabular-nums ${over ? 'font-medium text-red-600' : 'text-slate-500'}`}
        >
            {t('editor.counter', { length, limit })}
        </p>
    )
}
