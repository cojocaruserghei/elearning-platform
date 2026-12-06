import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { profileQueryKeys } from '../../profiles/hooks/use-my-profile'
import { usersApi } from '../api/users-api'
import type { ListUsersParams } from '../types'
import { usersQueryKeys } from './use-teachers'

const listKey = (params: ListUsersParams) => [...usersQueryKeys.all, 'list', params] as const

/** The Admin's user list (014 FR-009, 005 Gap 10). */
export function useUsers(params: ListUsersParams) {
    return useQuery({
        queryKey: listKey(params),
        queryFn: () => usersApi.listUsers(params),
        placeholderData: keepPreviousData,
    })
}

export type UserCommand =
    | { kind: 'roles'; roles: string[] }
    | { kind: 'status'; isActive: boolean }
    | { kind: 'unlock' }

/** Change roles, deactivate or reactivate, or unlock (005). Refreshes the profile and the list. */
export function useUserCommand(userId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: async (command: UserCommand) => {
            switch (command.kind) {
                case 'roles':
                    await usersApi.updateUserRoles(userId, command.roles)
                    break
                case 'status':
                    await usersApi.updateUserStatus(userId, command.isActive)
                    break
                default:
                    await usersApi.unlockUser(userId)
            }
        },
        onSettled: () => {
            void queryClient.invalidateQueries({ queryKey: profileQueryKeys.user(userId) })
            void queryClient.invalidateQueries({ queryKey: usersQueryKeys.all })
        },
    })
}
