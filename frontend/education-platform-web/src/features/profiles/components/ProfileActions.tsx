import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { getProblemMessageKey, type ProblemAction } from '../../../lib/problem-messages'
import { useUserCommand, type UserCommand } from '../../users/hooks/use-users'
import type { UserRoleName } from '../../users/types'
import type { FullUserProfile } from '../types'

const ROLES: UserRoleName[] = ['Admin', 'Teacher', 'Student']

const problemActions: Record<UserCommand['kind'], ProblemAction> = {
    roles: 'updateUserRoles',
    status: 'updateUserStatus',
    unlock: 'unlockUser',
}

/**
 * The Admin's actions on a profile (014 US2): change roles, deactivate or reactivate, unlock. They call
 * the 005 endpoints; the server's refusals (such as the last active admin) are shown as returned.
 */
export function ProfileActions({ profile }: { profile: FullUserProfile }) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const command = useUserCommand(profile.id)
    const [roles, setRoles] = useState<string[]>(profile.roles)
    const [confirmStatus, setConfirmStatus] = useState(false)
    const [lastKind, setLastKind] = useState<UserCommand['kind'] | null>(null)

    const rolesChanged = roles.length !== profile.roles.length || roles.some(name => !profile.roles.includes(name))

    const run = (next: UserCommand, done: string) => {
        setLastKind(next.kind)
        command.mutate(next, {
            onSuccess: () => {
                showToast(done)
                setConfirmStatus(false)
            },
        })
    }

    const error = command.isError && lastKind ? t(getProblemMessageKey(problemActions[lastKind], command.error)) : null

    return (
        <section aria-labelledby="profile-actions-title" className="space-y-5 rounded-xl border border-slate-200 bg-white p-6">
            <h3 id="profile-actions-title" className="text-lg font-semibold text-slate-900">{t('users.actions.title')}</h3>

            <fieldset className="space-y-2">
                <legend className="text-sm font-medium text-slate-700">{t('users.columns.roles')}</legend>
                <div className="flex flex-wrap gap-4">
                    {ROLES.map(name => (
                        <label key={name} className="flex items-center gap-2 text-sm text-slate-700">
                            <input
                                type="checkbox"
                                checked={roles.includes(name)}
                                onChange={event => setRoles(current => event.target.checked
                                    ? [...current, name]
                                    : current.filter(role => role !== name))}
                                className="size-4 rounded border-slate-300"
                            />
                            {t(`users.roles.${name}`)}
                        </label>
                    ))}
                </div>
                <button
                    type="button"
                    disabled={!rolesChanged || roles.length === 0 || command.isPending}
                    onClick={() => run({ kind: 'roles', roles }, t('users.actions.rolesSaved'))}
                    className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                >
                    {t('users.actions.saveRoles')}
                </button>
            </fieldset>

            <div className="flex flex-wrap gap-3 border-t border-slate-100 pt-5">
                <button
                    type="button"
                    disabled={command.isPending}
                    onClick={() => {
                        command.reset()
                        setConfirmStatus(true)
                    }}
                    className={profile.isActive
                        ? 'rounded-lg border border-red-200 px-4 py-2 text-sm font-medium text-red-600 hover:bg-red-50 disabled:opacity-50'
                        : 'rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50'}
                >
                    {profile.isActive ? t('users.actions.deactivate') : t('users.actions.reactivate')}
                </button>
                <button
                    type="button"
                    disabled={command.isPending}
                    onClick={() => run({ kind: 'unlock' }, t('users.actions.unlocked'))}
                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                >
                    {t('users.actions.unlock')}
                </button>
            </div>

            {error && !confirmStatus && (
                <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p>
            )}

            {confirmStatus && (
                <ConfirmDialog
                    open
                    destructive={profile.isActive}
                    title={profile.isActive ? t('users.actions.deactivateTitle') : t('users.actions.reactivateTitle')}
                    message={profile.isActive
                        ? t('users.actions.deactivateMessage', { name: profile.displayName })
                        : t('users.actions.reactivateMessage', { name: profile.displayName })}
                    confirmLabel={profile.isActive ? t('users.actions.deactivate') : t('users.actions.reactivate')}
                    pending={command.isPending}
                    error={error}
                    onCancel={() => {
                        command.reset()
                        setConfirmStatus(false)
                    }}
                    onConfirm={() => run(
                        { kind: 'status', isActive: !profile.isActive },
                        profile.isActive ? t('users.actions.deactivated') : t('users.actions.reactivated'),
                    )}
                />
            )}
        </section>
    )
}
