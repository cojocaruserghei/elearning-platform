import { useTranslation } from 'react-i18next'

import { Avatar } from '../../../components/ui/Avatar'
import { formatDate } from '../../../lib/date-time'
import type { UserProfile } from '../types'

/**
 * The top of `/users/:id` (014 contracts/profiles-ui.md): avatar, name and bio for everyone; the full
 * view adds email, registration date, language, roles and status. The limited view has no email field
 * at all (SC-001).
 */
export function ProfileHeader({ profile }: { profile: UserProfile }) {
    const { t, i18n } = useTranslation()

    return (
        <section aria-labelledby="profile-name" className="rounded-xl border border-slate-200 bg-white p-6">
            <div className="flex flex-col gap-5 sm:flex-row sm:items-start">
                <Avatar name={profile.displayName} avatarUrl={profile.avatarUrl} size="lg" decorative />

                <div className="min-w-0 flex-1 space-y-3">
                    <h2 id="profile-name" className="text-2xl font-semibold tracking-tight text-slate-900">
                        {profile.displayName}
                    </h2>

                    {profile.bio
                        ? <p className="text-sm whitespace-pre-line text-slate-700">{profile.bio}</p>
                        : <p className="text-sm text-slate-400">{t('users.profile.noBio')}</p>}

                    {profile.view === 'Full' && (
                        <dl className="grid gap-x-6 gap-y-2 pt-2 text-sm sm:grid-cols-2">
                            <div>
                                <dt className="text-slate-500">{t('profile.email')}</dt>
                                <dd className="break-all text-slate-900">{profile.email}</dd>
                            </div>
                            <div>
                                <dt className="text-slate-500">{t('profile.memberSince')}</dt>
                                <dd className="text-slate-900">{formatDate(profile.createdAt, i18n.language)}</dd>
                            </div>
                            <div>
                                <dt className="text-slate-500">{t('profile.preferredLanguage')}</dt>
                                <dd className="text-slate-900">
                                    {profile.preferredLanguage
                                        ? t(`profile.languages.${profile.preferredLanguage}`)
                                        : t('profile.languageNotSet')}
                                </dd>
                            </div>
                            <div>
                                <dt className="text-slate-500">{t('users.columns.roles')}</dt>
                                <dd className="text-slate-900">
                                    {profile.roles.map(name => t(`users.roles.${name}`, { defaultValue: name })).join(', ')}
                                </dd>
                            </div>
                            <div>
                                <dt className="text-slate-500">{t('users.columns.status')}</dt>
                                <dd className={profile.isActive ? 'text-emerald-700' : 'text-slate-500'}>
                                    {profile.isActive ? t('users.active') : t('users.inactive')}
                                </dd>
                            </div>
                        </dl>
                    )}
                </div>
            </div>
        </section>
    )
}
