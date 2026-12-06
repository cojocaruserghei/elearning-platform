import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { EmailNotificationsSwitch } from '../features/notifications/components/EmailNotificationsSwitch'
import { AvatarEditor } from '../features/profiles/components/AvatarEditor'
import { PasswordForm } from '../features/profiles/components/PasswordForm'
import { ProfileForm } from '../features/profiles/components/ProfileForm'
import { useMyProfile } from '../features/profiles/hooks/use-my-profile'

function Section({ id, title, children }: { id: string, title: string, children: ReactNode }) {
    return (
        <section aria-labelledby={id} className="max-w-2xl rounded-xl border border-slate-200 bg-white p-6">
            <h2 id={id} className="mb-4 text-lg font-semibold text-slate-900">{title}</h2>
            {children}
        </section>
    )
}

/** `/settings` (014 contracts/profiles-ui.md): Profile, Avatar, Password and Notifications. */
export function SettingsPage() {
    const { t, i18n } = useTranslation()
    const { data: profile, isLoading, isError, refetch } = useMyProfile()

    return (
        <PageContainer>
            <PageHeader title={t('settings.title')} description={t('settings.description')} />

            <div className="space-y-6">
                {isLoading && (
                    <div role="status" aria-label={t('common.loading')} className="max-w-2xl space-y-3 rounded-xl border border-slate-200 bg-white p-6">
                        <div className="h-5 w-40 animate-pulse rounded bg-slate-200" />
                        <div className="h-9 animate-pulse rounded bg-slate-100" />
                        <div className="h-24 animate-pulse rounded bg-slate-100" />
                    </div>
                )}

                {isError && (
                    <div className="max-w-2xl rounded-lg border border-red-200 bg-red-50 p-4">
                        <p className="text-sm font-medium text-red-800">{t('common.error')}</p>
                        <button
                            type="button"
                            onClick={() => refetch()}
                            className="mt-3 rounded-lg bg-red-700 px-3 py-1.5 text-sm font-medium text-white hover:bg-red-800"
                        >
                            {t('common.retry')}
                        </button>
                    </div>
                )}

                {profile && (
                    <>
                        <Section id="settings-profile" title={t('settings.profile.title')}>
                            <ProfileForm
                                key={profile.id}
                                profile={profile}
                                onLanguageSaved={language => i18n.changeLanguage(language)}
                            />
                        </Section>

                        <Section id="settings-avatar" title={t('settings.avatar.title')}>
                            <AvatarEditor profile={profile} />
                        </Section>

                        <Section id="settings-password" title={t('settings.password.title')}>
                            <PasswordForm />
                        </Section>
                    </>
                )}

                <Section id="settings-notifications" title={t('settings.notifications.title')}>
                    <EmailNotificationsSwitch />
                </Section>
            </div>
        </PageContainer>
    )
}
