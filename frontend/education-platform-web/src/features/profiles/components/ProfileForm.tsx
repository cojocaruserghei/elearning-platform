import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { CharacterCounter } from '../../../components/ui/CharacterCounter'
import { useToast } from '../../../components/ui/Toast'
import { fieldErrors } from '../field-errors'
import { useUpdateMyProfile } from '../hooks/use-profile-mutations'
import { LANGUAGES, MAX_BIO_LENGTH, MAX_DISPLAY_NAME_LENGTH } from '../profile-rules'
import type { Language, MyProfile } from '../types'

const inputClass =
    'w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100'

interface ProfileFormProps {
    profile: MyProfile
    /** Applies a saved language to the UI at once (contracts/profiles-ui.md). */
    onLanguageSaved?: (language: Language) => void | Promise<unknown>
}

/** The Profile section of `/settings` (014 US1 AC1, AC2). */
export function ProfileForm({ profile, onLanguageSaved }: ProfileFormProps) {
    const { t, i18n } = useTranslation()
    const { showToast } = useToast()
    const update = useUpdateMyProfile()

    const [displayName, setDisplayName] = useState(profile.displayName)
    const [bio, setBio] = useState(profile.bio ?? '')
    const [language, setLanguage] = useState<Language | ''>(profile.preferredLanguage ?? '')

    const trimmedName = displayName.trim()
    const nameError = trimmedName.length === 0
        ? t('profile.displayNameRequired')
        : trimmedName.length > MAX_DISPLAY_NAME_LENGTH
            ? t('profile.displayNameTooLong', { limit: MAX_DISPLAY_NAME_LENGTH })
            : null
    const bioTooLong = bio.trim().length > MAX_BIO_LENGTH
    const serverErrors = fieldErrors(update.error)

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()

        if (nameError || bioTooLong) {
            return
        }

        const preferredLanguage = language === '' ? null : language

        try {
            await update.mutateAsync({ displayName: trimmedName, bio: bio.trim() || null, preferredLanguage })
            // Switch first, so the toast is in the new language.
            if (preferredLanguage && preferredLanguage !== i18n.language) {
                await onLanguageSaved?.(preferredLanguage)
            }
            showToast(i18n.t('profile.saved'))
        } catch {
            // Shown through update.error.
        }
    }

    const createdAt = new Date(profile.createdAt).toLocaleDateString(i18n.language, { dateStyle: 'long' })

    return (
        <form onSubmit={handleSubmit} noValidate className="space-y-5">
            <dl className="grid gap-4 sm:grid-cols-2">
                <div>
                    <dt className="text-sm font-medium text-slate-700">{t('profile.email')}</dt>
                    <dd className="mt-1 text-sm text-slate-900">{profile.email}</dd>
                </div>
                <div>
                    <dt className="text-sm font-medium text-slate-700">{t('profile.memberSince')}</dt>
                    <dd className="mt-1 text-sm text-slate-900">{createdAt}</dd>
                </div>
            </dl>

            <div>
                <label htmlFor="profile-display-name" className="mb-1.5 block text-sm font-medium text-slate-700">
                    {t('profile.displayName')}
                </label>
                <input
                    id="profile-display-name"
                    type="text"
                    autoComplete="name"
                    value={displayName}
                    onChange={event => setDisplayName(event.target.value)}
                    aria-invalid={Boolean(nameError) || Boolean(serverErrors.displayname)}
                    aria-describedby={nameError ? 'profile-display-name-error' : undefined}
                    className={inputClass}
                />
                {(nameError || serverErrors.displayname) && (
                    <p id="profile-display-name-error" className="mt-1 text-xs text-red-700">
                        {nameError ?? serverErrors.displayname?.[0]}
                    </p>
                )}
            </div>

            <div>
                <label htmlFor="profile-bio" className="mb-1.5 block text-sm font-medium text-slate-700">
                    {t('profile.bio')}
                </label>
                <textarea
                    id="profile-bio"
                    rows={4}
                    value={bio}
                    onChange={event => setBio(event.target.value)}
                    aria-invalid={bioTooLong}
                    aria-describedby="profile-bio-counter"
                    placeholder={t('profile.bioPlaceholder')}
                    className={inputClass}
                />
                <div className="mt-1 flex items-start justify-between gap-4">
                    {bioTooLong
                        ? <p className="text-xs text-red-700">{t('profile.bioTooLong', { limit: MAX_BIO_LENGTH })}</p>
                        : <span />}
                    <CharacterCounter id="profile-bio-counter" length={bio.trim().length} limit={MAX_BIO_LENGTH} />
                </div>
            </div>

            <div>
                <label htmlFor="profile-language" className="mb-1.5 block text-sm font-medium text-slate-700">
                    {t('profile.preferredLanguage')}
                </label>
                <select
                    id="profile-language"
                    value={language}
                    onChange={event => setLanguage(event.target.value as Language | '')}
                    aria-describedby="profile-language-hint"
                    className={inputClass}
                >
                    <option value="">{t('profile.languageNotSet')}</option>
                    {LANGUAGES.map(code => (
                        <option key={code} value={code}>{t(`profile.languages.${code}`)}</option>
                    ))}
                </select>
                <p id="profile-language-hint" className="mt-1 text-xs text-slate-500">
                    {t('profile.preferredLanguageHint')}
                </p>
            </div>

            {update.isError && Object.keys(serverErrors).length === 0 && (
                <p role="alert" className="rounded-lg bg-red-50 px-3 py-2.5 text-sm text-red-700">
                    {t('common.unexpectedError')}
                </p>
            )}

            <button
                type="submit"
                disabled={update.isPending}
                className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:opacity-60"
            >
                {update.isPending ? t('profile.saving') : t('profile.save')}
            </button>
        </form>
    )
}
