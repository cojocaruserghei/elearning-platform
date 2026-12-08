import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom'

import { ApiError } from '../lib/api-client'
import { safeReturnTo, withReturnTo } from '../lib/return-to'
import { useRegister } from '../features/auth/hooks/use-register'
import { GoogleSignInButton } from '../features/auth/components/GoogleSignInButton'
import { GoogleSignInError } from '../features/auth/components/GoogleSignInError'
import { tokenStorage } from '../features/auth/token-storage'
import type { RegisterRequest } from '../features/auth/types'

const MIN_PASSWORD_LENGTH = 12

interface ValidationProblem {
    errors?: Record<string, string[]>
}

/** Field errors from the 400 ValidationProblemDetails, keyed by lower-case field name. */
function fieldErrors(error: unknown): Record<string, string[]> {
    if (!(error instanceof ApiError) || error.status !== 400) {
        return {}
    }

    const errors = (error.responseBody as ValidationProblem | undefined)?.errors ?? {}

    return Object.fromEntries(
        Object.entries(errors).map(([key, messages]) => [key.toLowerCase(), messages]),
    )
}

/** The UI language if it is one the account can keep (014 research R8). */
function registrationLanguage(language: string): RegisterRequest['preferredLanguage'] {
    return language === 'en' || language === 'ro' || language === 'ru' ? language : undefined
}

/**
 * Account registration (005 T040, built here for 006 User Story 3). Registering logs the user in
 * (005 FR-001a), so they continue straight to `returnTo` (006 FR-009, FR-010).
 */
export function RegisterPage() {
    const { t, i18n } = useTranslation()
    const navigate = useNavigate()
    const register = useRegister()
    const [searchParams] = useSearchParams()
    const returnTo = safeReturnTo(searchParams.get('returnTo'))

    const [displayName, setDisplayName] = useState('')
    const [email, setEmail] = useState('')
    const [password, setPassword] = useState('')

    if (tokenStorage.getAccessToken()) {
        return <Navigate to={returnTo} replace />
    }

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()

        try {
            await register.mutateAsync({
                email,
                password,
                displayName: displayName.trim() || undefined,
                preferredLanguage: registrationLanguage(i18n.resolvedLanguage ?? i18n.language),
            })
            navigate(returnTo, { replace: true })
        } catch {
            // The mutation exposes the error through register.error.
        }
    }

    const errors = fieldErrors(register.error)
    const emailTaken = (errors.email?.length ?? 0) > 0
    const tooManyRequests = register.error instanceof ApiError && register.error.status === 429
    const generalError = register.isError && Object.keys(errors).length === 0

    return (
        <div className="flex min-h-screen items-center justify-center bg-slate-50 px-4 py-12">
            <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
                <div className="mb-8 text-center">
                    <h1 className="text-2xl font-bold tracking-tight text-slate-900">
                        {t('auth.registerTitle')}
                    </h1>
                    <p className="mt-2 text-sm text-slate-500">{t('auth.registerDescription')}</p>
                </div>

                {/* 023: Google sign-up above the unchanged form. */}
                <GoogleSignInError />
                <GoogleSignInButton from="register" returnTo={returnTo} />

                <form onSubmit={handleSubmit} className="space-y-5">
                    <div>
                        <label htmlFor="displayName" className="mb-1.5 block text-sm font-medium text-slate-700">
                            {t('auth.displayName')}
                        </label>
                        <input
                            id="displayName"
                            type="text"
                            autoComplete="name"
                            maxLength={256}
                            value={displayName}
                            onChange={(event) => setDisplayName(event.target.value)}
                            aria-describedby="displayName-hint"
                            className="w-full rounded-lg border border-slate-300 px-3 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
                        />
                        <p id="displayName-hint" className="mt-1 text-xs text-slate-500">
                            {t('auth.displayNameHint')}
                        </p>
                    </div>

                    <div>
                        <label htmlFor="email" className="mb-1.5 block text-sm font-medium text-slate-700">
                            {t('auth.email')}
                        </label>
                        <input
                            id="email"
                            type="email"
                            autoComplete="email"
                            required
                            maxLength={256}
                            value={email}
                            onChange={(event) => setEmail(event.target.value)}
                            aria-invalid={emailTaken}
                            aria-describedby={emailTaken ? 'email-error' : undefined}
                            className="w-full rounded-lg border border-slate-300 px-3 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
                            placeholder="you@example.com"
                        />
                        {emailTaken && (
                            <p id="email-error" className="mt-1 text-xs text-red-700">{t('auth.emailTaken')}</p>
                        )}
                    </div>

                    <div>
                        <label htmlFor="password" className="mb-1.5 block text-sm font-medium text-slate-700">
                            {t('auth.password')}
                        </label>
                        <input
                            id="password"
                            type="password"
                            autoComplete="new-password"
                            required
                            minLength={MIN_PASSWORD_LENGTH}
                            value={password}
                            onChange={(event) => setPassword(event.target.value)}
                            aria-invalid={(errors.password?.length ?? 0) > 0}
                            aria-describedby="password-rules"
                            className="w-full rounded-lg border border-slate-300 px-3 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
                        />
                        <p
                            id="password-rules"
                            className={`mt-1 text-xs ${errors.password ? 'text-red-700' : 'text-slate-500'}`}
                        >
                            {t('auth.passwordRules', { count: MIN_PASSWORD_LENGTH })}
                        </p>
                    </div>

                    {(generalError || tooManyRequests) && (
                        <div role="alert" className="rounded-lg bg-red-50 px-3 py-2.5 text-sm text-red-700">
                            {tooManyRequests ? t('catalog.tooManyRequests') : t('common.unexpectedError')}
                        </div>
                    )}

                    <button
                        type="submit"
                        disabled={register.isPending}
                        className="w-full rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                    >
                        {register.isPending ? t('auth.creatingAccount') : t('auth.createAccount')}
                    </button>
                </form>

                <div className="mt-6 space-y-2 border-t border-slate-100 pt-5 text-center text-sm text-slate-500">
                    <p>
                        {t('auth.haveAccount')}{' '}
                        <Link
                            to={withReturnTo('/login', returnTo)}
                            className="font-medium text-indigo-600 hover:text-indigo-800"
                        >
                            {t('auth.signIn')}
                        </Link>
                    </p>
                    <p>
                        <Link to="/catalog" className="font-medium text-indigo-600 hover:text-indigo-800">
                            {t('catalog.browseCourses')}
                        </Link>
                    </p>
                </div>
            </div>
        </div>
    )
}
