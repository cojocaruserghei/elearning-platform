import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { EmailNotificationsSwitch } from '../features/notifications/components/EmailNotificationsSwitch'

/** `/settings`: for now only the Notifications section (011 US4). */
export function SettingsPage() {
    const { t } = useTranslation()

    return (
        <PageContainer>
            <PageHeader title={t('settings.title')} description={t('settings.description')} />

            <section
                aria-labelledby="settings-notifications"
                className="max-w-2xl rounded-xl border border-slate-200 bg-white p-6"
            >
                <h2 id="settings-notifications" className="mb-4 text-lg font-semibold text-slate-900">
                    {t('settings.notifications.title')}
                </h2>
                <EmailNotificationsSwitch />
            </section>
        </PageContainer>
    )
}
