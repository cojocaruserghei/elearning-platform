
import { useState, type FormEvent } from 'react'
import {Navigate, useNavigate} from 'react-router-dom'
import { useTranslation } from 'react-i18next'

import { ApiError } from '../lib/api-client'
import { useLogin } from '../features/auth/hooks/use-login'
import {tokenStorage} from "../features/auth/token-storage.ts";

export function LoginPage() {



    const { t } = useTranslation()
    const navigate = useNavigate()
    const login = useLogin()

    const [email, setEmail] = useState('')
    const [password, setPassword] = useState('')

    if (tokenStorage.getAccessToken()) {
        return <Navigate to="/" replace />
    }

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()

        try {
            await login.mutateAsync({ email, password })
            navigate('/', { replace: true })
        } catch {
            // The mutation exposes the error through login.error.
        }
    }

    const errorMessage =
        login.error instanceof ApiError && login.error.status === 401
            ? t('auth.invalidCredentials')
            : login.isError
                ? t('common.unexpectedError')
                : null
    if (tokenStorage.getAccessToken()) {
        return <Navigate to="/" replace />
    }

    return (
        <div className="flex min-h-screen items-center justify-center bg-slate-50 px-4 py-12">
            <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
                <div className="mb-8 text-center">
                    <h1 className="text-2xl font-bold tracking-tight text-slate-900">
                        {t('auth.title')}
                    </h1>

                    <p className="mt-2 text-sm text-slate-500">
                        {t('auth.description')}
                    </p>
                </div>

                <form onSubmit={handleSubmit} className="space-y-5">
                    <div>
                        <label
                            htmlFor="email"
                            className="mb-1.5 block text-sm font-medium text-slate-700"
                        >
                            {t('auth.email')}
                        </label>

                        <input
                            id="email"
                            type="email"
                            autoComplete="username"
                            required
                            value={email}
                            onChange={(event) => setEmail(event.target.value)}
                            className="w-full rounded-lg border border-slate-300 px-3 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
                            placeholder="you@example.com"
                        />
                    </div>

                    <div>
                        <label
                            htmlFor="password"
                            className="mb-1.5 block text-sm font-medium text-slate-700"
                        >
                            {t('auth.password')}
                        </label>

                        <input
                            id="password"
                            type="password"
                            autoComplete="current-password"
                            required
                            value={password}
                            onChange={(event) => setPassword(event.target.value)}
                            className="w-full rounded-lg border border-slate-300 px-3 py-2.5 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
                        />
                    </div>

                    {errorMessage && (
                        <div
                            role="alert"
                            className="rounded-lg bg-red-50 px-3 py-2.5 text-sm text-red-700"
                        >
                            {errorMessage}
                        </div>
                    )}

                    <button
                        type="submit"
                        disabled={login.isPending}
                        className="w-full rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                    >
                        {login.isPending ? t('auth.signingIn') : t('auth.signIn')}
                    </button>
                </form>
            </div>
        </div>
    )
}
