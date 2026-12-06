import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'

import { Avatar } from '../components/ui/Avatar'
import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { formatDate } from '../lib/date-time'
import { useUsers } from '../features/users/hooks/use-users'
import type { UserRoleName, UserStatusFilter } from '../features/users/types'

const SEARCH_DELAY_MS = 300
const PAGE_SIZE = 20
const ROLES: UserRoleName[] = ['Admin', 'Teacher', 'Student']

/** `/users` (014 US2, contracts/profiles-ui.md): every account, for Admins. A row opens the profile. */
export function UsersPage() {
    const { t, i18n } = useTranslation()
    const navigate = useNavigate()
    const [search, setSearch] = useState('')
    const [debouncedSearch, setDebouncedSearch] = useState('')
    const [role, setRole] = useState<UserRoleName | ''>('')
    const [status, setStatus] = useState<UserStatusFilter>('')
    const [page, setPage] = useState(1)

    useEffect(() => {
        const timer = window.setTimeout(() => {
            setDebouncedSearch(search.trim())
            setPage(1)
        }, SEARCH_DELAY_MS)

        return () => window.clearTimeout(timer)
    }, [search])

    const { data, isLoading, isError, refetch } = useUsers({
        search: debouncedSearch,
        role,
        status,
        page,
        pageSize: PAGE_SIZE,
    })

    const users = data?.items ?? []
    const selectClass = 'rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-700'

    return (
        <PageContainer>
            <PageHeader title={t('users.title')} description={t('users.description')} />

            <div className="flex flex-col gap-3 sm:flex-row">
                <label className="flex-1">
                    <span className="sr-only">{t('users.search')}</span>
                    <input
                        type="search"
                        value={search}
                        onChange={event => setSearch(event.target.value)}
                        placeholder={t('users.searchPlaceholder')}
                        className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    />
                </label>
                <label>
                    <span className="sr-only">{t('users.roleFilter')}</span>
                    <select
                        value={role}
                        onChange={event => {
                            setRole(event.target.value as UserRoleName | '')
                            setPage(1)
                        }}
                        className={selectClass}
                    >
                        <option value="">{t('users.allRoles')}</option>
                        {ROLES.map(name => <option key={name} value={name}>{t(`users.roles.${name}`)}</option>)}
                    </select>
                </label>
                <label>
                    <span className="sr-only">{t('users.statusFilter')}</span>
                    <select
                        value={status}
                        onChange={event => {
                            setStatus(event.target.value as UserStatusFilter)
                            setPage(1)
                        }}
                        className={selectClass}
                    >
                        <option value="">{t('users.allStatuses')}</option>
                        <option value="active">{t('users.active')}</option>
                        <option value="inactive">{t('users.inactive')}</option>
                    </select>
                </label>
            </div>

            <div>
                {isLoading && (
                    <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                        {[0, 1, 2, 3].map(index => <div key={index} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}
                    </div>
                )}

                {isError && (
                    <div role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                        {t('users.loadError')}
                        <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                            {t('common.retry')}
                        </button>
                    </div>
                )}

                {!isLoading && !isError && users.length === 0 && (
                    <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                        {t('users.empty')}
                    </p>
                )}

                {users.length > 0 && (
                    <div className="overflow-x-auto rounded-xl border border-slate-200">
                        <table className="min-w-full divide-y divide-slate-200 text-sm">
                            <thead className="bg-slate-50 text-left text-xs font-medium tracking-wide text-slate-500 uppercase">
                                <tr>
                                    <th scope="col" className="px-4 py-3">{t('users.columns.name')}</th>
                                    <th scope="col" className="px-4 py-3">{t('users.columns.email')}</th>
                                    <th scope="col" className="px-4 py-3">{t('users.columns.roles')}</th>
                                    <th scope="col" className="px-4 py-3">{t('users.columns.status')}</th>
                                    <th scope="col" className="px-4 py-3">{t('users.columns.registered')}</th>
                                </tr>
                            </thead>
                            <tbody className="divide-y divide-slate-100 bg-white">
                                {users.map(user => (
                                    <tr
                                        key={user.id}
                                        onClick={() => navigate(`/users/${user.id}`)}
                                        className="cursor-pointer hover:bg-slate-50"
                                    >
                                        <td className="px-4 py-3">
                                            <div className="flex items-center gap-3">
                                                <Avatar name={user.displayName} avatarUrl={user.avatarUrl} size="sm" decorative />
                                                <a
                                                    href={`/users/${user.id}`}
                                                    onClick={event => {
                                                        event.preventDefault()
                                                        event.stopPropagation()
                                                        navigate(`/users/${user.id}`)
                                                    }}
                                                    className="font-medium text-slate-900 hover:underline"
                                                >
                                                    {user.displayName}
                                                </a>
                                            </div>
                                        </td>
                                        <td className="px-4 py-3 text-slate-600">{user.email}</td>
                                        <td className="px-4 py-3 text-slate-600">
                                            {user.roles.map(name => t(`users.roles.${name}`, { defaultValue: name })).join(', ')}
                                        </td>
                                        <td className="px-4 py-3">
                                            <span className={user.isActive ? 'text-emerald-700' : 'text-slate-500'}>
                                                {user.isActive ? t('users.active') : t('users.inactive')}
                                            </span>
                                        </td>
                                        <td className="px-4 py-3 text-slate-600">{formatDate(user.createdAt, i18n.language)}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}

                {(data?.totalPages ?? 0) > 1 && (
                    <div className="mt-4 flex items-center justify-between">
                        <p className="text-sm text-slate-500">
                            {t('courses.pagination', { currentPage: data!.page, totalPages: data!.totalPages })}
                        </p>
                        <div className="flex gap-2">
                            <button
                                type="button"
                                disabled={page <= 1}
                                onClick={() => setPage(current => current - 1)}
                                className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 disabled:opacity-50"
                            >
                                {t('common.previous')}
                            </button>
                            <button
                                type="button"
                                disabled={page >= (data?.totalPages ?? 1)}
                                onClick={() => setPage(current => current + 1)}
                                className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 disabled:opacity-50"
                            >
                                {t('common.next')}
                            </button>
                        </div>
                    </div>
                )}
            </div>
        </PageContainer>
    )
}
