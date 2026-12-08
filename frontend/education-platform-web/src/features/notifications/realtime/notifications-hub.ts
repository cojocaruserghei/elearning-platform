import {
    HttpTransportType,
    HubConnectionBuilder,
    HubConnectionState,
    LogLevel,
    type HubConnection,
    type IRetryPolicy,
} from '@microsoft/signalr'

import { apiBaseUrl } from '../../../lib/api-client'
import { tokenStorage } from '../../auth/token-storage'
import type { NotificationMessage } from '../types'

/** Reconnect delays (research R5): 0, 2, 5, 10 and 30 seconds, then every 30 seconds for good. */
export const NOTIFICATIONS_RECONNECT_DELAYS_MS = [0, 2_000, 5_000, 10_000, 30_000]

export const notificationsRetryPolicy: IRetryPolicy = {
    nextRetryDelayInMilliseconds: context =>
        NOTIFICATIONS_RECONNECT_DELAYS_MS[context.previousRetryCount] ?? 30_000,
}

/** Every server → client event of `NotificationsHub` (022 contracts/notifications-hub.md). */
export interface NotificationsHubEvents {
    NotificationReceived: (notification: NotificationMessage) => void
    NotificationUpdated: (notification: NotificationMessage) => void
    NotificationsRead: () => void
}

export type NotificationsHubEventName = keyof NotificationsHubEvents

/** What the provider needs from a connection; tests pass a fake. */
export interface NotificationsHubConnection {
    readonly state: HubConnectionState
    on<TName extends NotificationsHubEventName>(name: TName, handler: NotificationsHubEvents[TName]): () => void
    onReconnected(handler: () => void): void
    start(): Promise<void>
    stop(): Promise<void>
}

/**
 * The connection to `/hubs/notifications`. Before each connect, `beforeConnect` makes one authenticated
 * API call, so an expired access token is refreshed first (research R5). The token travels as
 * `access_token` and is never logged (log level Warning).
 */
export function createNotificationsHub(beforeConnect: () => Promise<unknown>): NotificationsHubConnection {
    const connection = new HubConnectionBuilder()
        .withUrl(`${apiBaseUrl}/hubs/notifications`, {
            accessTokenFactory: async () => {
                try {
                    await beforeConnect()
                } catch {
                    // The connect attempt itself reports the failure; the poll keeps the count right.
                }

                return tokenStorage.getAccessToken() ?? ''
            },
            transport: HttpTransportType.WebSockets | HttpTransportType.LongPolling,
        })
        .withAutomaticReconnect(notificationsRetryPolicy)
        .configureLogging(LogLevel.None)
        .build()

    return new NotificationsHub(connection)
}

/** Typed events over a SignalR connection. The hub has no client → server methods. */
export class NotificationsHub implements NotificationsHubConnection {
    readonly connection: HubConnection

    constructor(connection: HubConnection) {
        this.connection = connection
    }

    get state(): HubConnectionState {
        return this.connection.state
    }

    on<TName extends NotificationsHubEventName>(name: TName, handler: NotificationsHubEvents[TName]): () => void {
        const callback = handler as (...args: unknown[]) => void
        this.connection.on(name, callback)

        return () => this.connection.off(name, callback)
    }

    onReconnected(handler: () => void): void {
        this.connection.onreconnected(() => handler())
    }

    start(): Promise<void> {
        return this.connection.start()
    }

    stop(): Promise<void> {
        return this.connection.stop()
    }
}
