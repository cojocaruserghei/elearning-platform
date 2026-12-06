import { useId, useState, type ChangeEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { Avatar } from '../../../components/ui/Avatar'
import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { errorCode } from '../field-errors'
import { useRemoveAvatar, useUploadAvatar } from '../hooks/use-profile-mutations'
import { AVATAR_EXTENSIONS, checkAvatarFile } from '../profile-rules'
import type { MyProfile } from '../types'

/** The Avatar section of `/settings` (014 US1 AC3, AC4). */
export function AvatarEditor({ profile }: { profile: MyProfile }) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const inputId = useId()
    const upload = useUploadAvatar()
    const remove = useRemoveAvatar()
    const [clientError, setClientError] = useState<string | null>(null)
    const [confirming, setConfirming] = useState(false)

    async function handleFile(event: ChangeEvent<HTMLInputElement>) {
        const file = event.target.files?.[0]
        event.target.value = ''

        if (!file) {
            return
        }

        const problem = checkAvatarFile(file)
        if (problem) {
            setClientError(problem === 'tooLarge' ? t('profile.avatar.tooLarge') : t('profile.avatar.typeNotAllowed'))
            return
        }

        setClientError(null)
        try {
            await upload.mutateAsync(file)
        } catch {
            // Shown through upload.error.
        }
    }

    async function handleRemove() {
        try {
            await remove.mutateAsync()
            setConfirming(false)
            showToast(t('profile.avatar.removed'))
        } catch {
            // Shown inside the dialog.
        }
    }

    const uploadErrorCode = errorCode(upload.error)
    const uploadError = upload.isError
        ? t(`profile.avatar.errors.${uploadErrorCode ?? 'unknown'}`, { defaultValue: t('common.unexpectedError') })
        : null
    const status = profile.avatarStatus
    const hasAvatar = Boolean(profile.avatarUrl) || status === 'Pending'

    return (
        <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
            <Avatar name={profile.displayName} avatarUrl={profile.avatarUrl} size="lg" />

            <div className="space-y-2">
                {status === 'Pending' && (
                    <p role="status" className="text-sm text-slate-600">{t('profile.avatar.pending')}</p>
                )}
                {status === 'Rejected' && !upload.isPending && (
                    <p role="alert" className="text-sm text-red-700">{t('profile.avatar.rejected')}</p>
                )}

                <div className="flex flex-wrap gap-2">
                    <label
                        htmlFor={inputId}
                        className="cursor-pointer rounded-lg bg-indigo-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-indigo-700 focus-within:outline focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-indigo-600"
                    >
                        {upload.isPending ? t('profile.avatar.uploading') : t('profile.avatar.upload')}
                        <input
                            id={inputId}
                            type="file"
                            accept={AVATAR_EXTENSIONS.join(',')}
                            onChange={handleFile}
                            disabled={upload.isPending}
                            className="sr-only"
                        />
                    </label>

                    {hasAvatar && (
                        <button
                            type="button"
                            onClick={() => setConfirming(true)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
                        >
                            {t('profile.avatar.remove')}
                        </button>
                    )}
                </div>

                <p className="text-xs text-slate-500">{t('profile.avatar.hint')}</p>

                {(clientError || uploadError) && (
                    <p role="alert" className="text-sm text-red-700">{clientError ?? uploadError}</p>
                )}
            </div>

            <ConfirmDialog
                open={confirming}
                title={t('profile.avatar.removeTitle')}
                message={t('profile.avatar.removeMessage')}
                confirmLabel={t('profile.avatar.remove')}
                destructive
                pending={remove.isPending}
                error={remove.isError ? t('common.unexpectedError') : null}
                onConfirm={handleRemove}
                onCancel={() => setConfirming(false)}
            />
        </div>
    )
}
