import { createContext, useCallback, useContext, useMemo, useRef, useState, type ReactNode } from 'react'
import { CircleAlert, CircleCheck, X } from 'lucide-react'

const TOAST_DURATION_MS = 5000
const MAX_TOASTS = 3

type ToastTone = 'success' | 'error'

interface ToastItem {
    id: number
    message: string
    tone: ToastTone
}

interface ToastContextValue {
    showToast: (message: string, tone?: ToastTone) => void
}

const ToastContext = createContext<ToastContextValue | null>(null)

/**
 * Success messages such as "Course created" (007 research R5), and errors whose screen is about to change
 * (029). Toasts are announced politely to screen readers, close after 5 seconds or on click, and at most
 * three are shown.
 */
export function ToastProvider({ children }: { children: ReactNode }) {
    const [toasts, setToasts] = useState<ToastItem[]>([])
    const nextId = useRef(0)

    const dismiss = useCallback((id: number) => {
        setToasts(current => current.filter(toast => toast.id !== id))
    }, [])

    const showToast = useCallback((message: string, tone: ToastTone = 'success') => {
        const id = ++nextId.current

        setToasts(current => [...current, { id, message, tone }].slice(-MAX_TOASTS))
        window.setTimeout(() => dismiss(id), TOAST_DURATION_MS)
    }, [dismiss])

    const value = useMemo(() => ({ showToast }), [showToast])

    return (
        <ToastContext.Provider value={value}>
            {children}

            <div
                role="status"
                aria-live="polite"
                className="pointer-events-none fixed inset-x-4 bottom-4 z-50 flex flex-col items-center gap-2 sm:inset-x-auto sm:right-6 sm:items-end"
            >
                {toasts.map(toast => (
                    <button
                        key={toast.id}
                        type="button"
                        onClick={() => dismiss(toast.id)}
                        className="pointer-events-auto flex max-w-sm items-center gap-3 rounded-lg bg-slate-900 px-4 py-3 text-left text-sm text-white shadow-lg"
                    >
                        {toast.tone === 'error'
                            ? <CircleAlert aria-hidden="true" className="size-5 shrink-0 text-red-400" />
                            : <CircleCheck aria-hidden="true" className="size-5 shrink-0 text-emerald-400" />}
                        <span>{toast.message}</span>
                        <X aria-hidden="true" className="size-4 shrink-0 text-slate-400" />
                    </button>
                ))}
            </div>
        </ToastContext.Provider>
    )
}

// eslint-disable-next-line react-refresh/only-export-components
export function useToast(): ToastContextValue {
    const context = useContext(ToastContext)

    if (!context) {
        throw new Error('useToast must be used inside ToastProvider')
    }

    return context
}
