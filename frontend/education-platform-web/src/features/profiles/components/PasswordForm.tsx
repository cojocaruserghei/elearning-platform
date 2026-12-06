import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { useToast } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { fieldErrors } from '../field-errors'
import { useChangePassword } from '../hooks/use-profile-mutations'
import { MIN_PASSWORD_LENGTH, passwordProblem } from '../profile-rules'

const inputClass =
    'w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100'

/** The Password section of `/settings` (014 US1 AC5, research R7). */
export function PasswordForm() {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const change = useChangePassword()

    const [currentPassword, setCurrentPassword] = useState('')
    const [newPassword, setNewPassword] = useState('')
    const [confirmation, setConfirmation] = useState('')
    const [submitted, setSubmitted] = useState(false)

    const rule = passwordProblem(newPassword)
    const newError = submitted && rule ? t(`profile.password.rules.${rule}`, { count: MIN_PASSWORD_LENGTH }) : null
    const sameError = submitted && !rule && newPassword === currentPassword ? t('profile.password.same') : null
    const mismatch = submitted && confirmation !== newPassword ? t('profile.password.mismatch') : null
    const server = fieldErrors(change.error)
    const wrongCurrent = (server.currentpassword?.length ?? 0) > 0
    const serverNew = server.newpassword?.[0] ?? null
    const tooManyRequests = change.error instanceof ApiError && change.error.status === 429
    const generalError = change.isError && !wrongCurrent && !serverNew && !tooManyRequests

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        setSubmitted(true)

        if (!currentPassword || rule || newPassword === currentPassword || confirmation !== newPassword) {
            return
        }

        try {
            await change.mutateAsync({ currentPassword, newPassword })
            setCurrentPassword('')
            setNewPassword('')
            setConfirmation('')
            setSubmitted(false)
            showToast(t('profile.password.changed'))
        } catch {
            // Shown through change.error.
        }
    }

    return (
        <form onSubmit={handleSubmit} noValidate className="max-w-md space-y-4">
            <div>
                <label htmlFor="password-current" className="mb-1.5 block text-sm font-medium text-slate-700">
                    {t('profile.password.current')}
                </label>
                <input
                    id="password-current"
                    type="password"
                    autoComplete="current-password"
                    value={currentPassword}
                    onChange={event => setCurrentPassword(event.target.value)}
                    aria-invalid={wrongCurrent}
                    aria-describedby={wrongCurrent ? 'password-current-error' : undefined}
                    className={inputClass}
                />
                {wrongCurrent && (
                    <p id="password-current-error" className="mt-1 text-xs text-red-700">{t('profile.password.wrong')}</p>
                )}
            </div>

            <div>
                <label htmlFor="password-new" className="mb-1.5 block text-sm font-medium text-slate-700">
                    {t('profile.password.new')}
                </label>
                <input
                    id="password-new"
                    type="password"
                    autoComplete="new-password"
                    value={newPassword}
                    onChange={event => setNewPassword(event.target.value)}
                    aria-invalid={Boolean(newError ?? sameError ?? serverNew)}
                    aria-describedby="password-new-rules"
                    className={inputClass}
                />
                <p
                    id="password-new-rules"
                    className={`mt-1 text-xs ${newError ?? sameError ?? serverNew ? 'text-red-700' : 'text-slate-500'}`}
                >
                    {newError ?? sameError ?? serverNew ?? t('auth.passwordRules', { count: MIN_PASSWORD_LENGTH })}
                </p>
            </div>

            <div>
                <label htmlFor="password-confirm" className="mb-1.5 block text-sm font-medium text-slate-700">
                    {t('profile.password.confirm')}
                </label>
                <input
                    id="password-confirm"
                    type="password"
                    autoComplete="new-password"
                    value={confirmation}
                    onChange={event => setConfirmation(event.target.value)}
                    aria-invalid={Boolean(mismatch)}
                    aria-describedby={mismatch ? 'password-confirm-error' : undefined}
                    className={inputClass}
                />
                {mismatch && (
                    <p id="password-confirm-error" className="mt-1 text-xs text-red-700">{mismatch}</p>
                )}
            </div>

            {(generalError || tooManyRequests) && (
                <p role="alert" className="rounded-lg bg-red-50 px-3 py-2.5 text-sm text-red-700">
                    {tooManyRequests ? t('catalog.tooManyRequests') : t('common.unexpectedError')}
                </p>
            )}

            <button
                type="submit"
                disabled={change.isPending}
                className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:opacity-60"
            >
                {change.isPending ? t('profile.password.changing') : t('profile.password.submit')}
            </button>
        </form>
    )
}
