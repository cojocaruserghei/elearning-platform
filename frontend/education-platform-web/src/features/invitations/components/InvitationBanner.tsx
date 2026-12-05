import { useTranslation } from 'react-i18next'
import { MailOpen, TriangleAlert } from 'lucide-react'

import { useInvitationPreview } from '../hooks/use-invitation-preview'

interface InvitationBannerProps {
    courseId: string
    token: string
}

/**
 * The banner on a catalog page opened from an invitation link (008 US2). It never names the
 * recipient; whether the link is still usable comes from the preview.
 */
export function InvitationBanner({ courseId, token }: InvitationBannerProps) {
    const { t } = useTranslation()
    const { data: preview, isPending, isError } = useInvitationPreview(token)

    if (isPending) {
        return null
    }

    // A failed preview (for example 429) says nothing about the invitation, so nothing is shown.
    if (isError) {
        return null
    }

    if (!preview || !preview.isUsable || preview.courseId !== courseId) {
        return (
            <div role="status" className="flex items-start gap-3 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
                <TriangleAlert aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
                <p>{t('invitations.banner.notValid')}</p>
            </div>
        )
    }

    return (
        <div role="status" className="flex items-start gap-3 rounded-xl border border-indigo-200 bg-indigo-50 p-4 text-sm text-indigo-900">
            <MailOpen aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
            <p>{t('invitations.banner.invited', { teacher: preview.teacherDisplayName })}</p>
        </div>
    )
}
