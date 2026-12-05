import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Check, Copy } from 'lucide-react'

import type { InvitationRecipientResult, SendInvitationsResponse } from '../types'

interface InviteResultsProps {
    response: SendInvitationsResponse
    /** Display names of the students that were picked, by ID. */
    studentNames: ReadonlyMap<string, string>
}

const outcomeStyles: Record<InvitationRecipientResult['outcome'], string> = {
    invited: 'text-emerald-700',
    alreadyEnrolled: 'text-slate-600',
    alreadyInvited: 'text-slate-600',
    declined: 'text-amber-700',
    invalidEmail: 'text-red-700',
    notAStudent: 'text-red-700',
}

function CopyLinkButton({ link }: { link: string }) {
    const { t } = useTranslation()
    const [copied, setCopied] = useState(false)

    const copy = async () => {
        try {
            await navigator.clipboard.writeText(`${window.location.origin}${link}`)
            setCopied(true)
            window.setTimeout(() => setCopied(false), 2000)
        } catch {
            setCopied(false)
        }
    }

    return (
        <button
            type="button"
            onClick={() => void copy()}
            className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
        >
            {copied ? <Check aria-hidden="true" className="size-3.5" /> : <Copy aria-hidden="true" className="size-3.5" />}
            {copied ? t('invitations.results.copied') : t('invitations.results.copyLink')}
        </button>
    )
}

/**
 * One row per recipient with its outcome (008 FR-004). An invited row offers its link, which only
 * this response carries (FR-007).
 */
export function InviteResults({ response, studentNames }: InviteResultsProps) {
    const { t } = useTranslation()

    return (
        <div className="space-y-3">
            <p role="status" className="text-sm text-slate-700">
                {t('invitations.results.summary', {
                    invited: response.invited,
                    skipped: response.skipped,
                    remaining: response.remainingToday,
                })}
            </p>

            <div className="max-h-72 overflow-y-auto rounded-lg border border-slate-200">
                <table className="min-w-full divide-y divide-slate-200 text-sm">
                    <thead className="bg-slate-50 text-left text-xs font-medium tracking-wide text-slate-500 uppercase">
                        <tr>
                            <th scope="col" className="px-3 py-2">{t('invitations.results.recipient')}</th>
                            <th scope="col" className="px-3 py-2">{t('invitations.results.outcome')}</th>
                            <th scope="col" className="px-3 py-2"><span className="sr-only">{t('invitations.results.link')}</span></th>
                        </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100 bg-white">
                        {response.results.map((row, index) => (
                            <tr key={`${row.studentId ?? row.email}-${index}`}>
                                <td className="px-3 py-2 break-all text-slate-900">
                                    {row.studentId ? studentNames.get(row.studentId) ?? t('invitations.results.student') : row.email}
                                </td>
                                <td className={`px-3 py-2 font-medium ${outcomeStyles[row.outcome]}`}>
                                    {t(`invitations.outcomes.${row.outcome}`)}
                                </td>
                                <td className="px-3 py-2 text-right">
                                    {row.outcome === 'invited' && row.link && <CopyLinkButton link={row.link} />}
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </div>
    )
}
