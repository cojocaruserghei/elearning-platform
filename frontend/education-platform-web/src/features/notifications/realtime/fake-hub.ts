import { HubConnectionState } from '@microsoft/signalr'
import { vi } from 'vitest'

import type { NotificationMessage } from '../types'
import type { NotificationsHubConnection, NotificationsHubEvents } from './notifications-hub'

/** A notifications hub for tests: `emit` plays a server message. */
export class FakeHub implements NotificationsHubConnection {
    state = HubConnectionState.Disconnected
    handlers = new Map<string, (...args: unknown[]) => void>()
    reconnected: (() => void) | null = null
    start = vi.fn(async () => {
        this.state = HubConnectionState.Connected
    })
    stop = vi.fn(async () => {
        this.state = HubConnectionState.Disconnected
    })

    on<TName extends keyof NotificationsHubEvents>(name: TName, handler: NotificationsHubEvents[TName]) {
        this.handlers.set(name, handler as (...args: unknown[]) => void)
        return () => this.handlers.delete(name)
    }

    onReconnected(handler: () => void) {
        this.reconnected = handler
    }

    emit(name: keyof NotificationsHubEvents, ...args: unknown[]) {
        this.handlers.get(name)?.(...args)
    }
}

export function testMessage(overrides: Partial<NotificationMessage> = {}): NotificationMessage {
    return {
        id: 'n1',
        type: 'MaterialAdded',
        payload: { courseId: 'c1', courseTitle: 'Algebra', count: 1, latestTitle: 'Week 1 slides' },
        createdAt: '2026-12-08T10:00:00Z',
        readAt: null,
        ...overrides,
    }
}
