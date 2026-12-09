import Markdown, { type Components } from 'react-markdown'

interface MarkdownContentProps {
    children: string
    className?: string
}

const allowedProtocols = ['http:', 'https:', 'mailto:']

/**
 * Keeps only http, https and mailto links, and relative ones. Anything else (javascript:, data:, ...)
 * becomes an empty URL.
 */
function safeUrl(url: string): string {
    try {
        const parsed = new URL(url, window.location.origin)

        return allowedProtocols.includes(parsed.protocol) ? url : ''
    } catch {
        return ''
    }
}

const components: Components = {
    h1: ({ children }) => <h3 className="mt-6 text-xl font-semibold text-slate-900 first:mt-0">{children}</h3>,
    h2: ({ children }) => <h3 className="mt-6 text-lg font-semibold text-slate-900 first:mt-0">{children}</h3>,
    h3: ({ children }) => <h4 className="mt-5 text-base font-semibold text-slate-900 first:mt-0">{children}</h4>,
    h4: ({ children }) => <h5 className="mt-4 text-sm font-semibold text-slate-900 first:mt-0">{children}</h5>,
    h5: ({ children }) => <h6 className="mt-4 text-sm font-semibold text-slate-900 first:mt-0">{children}</h6>,
    h6: ({ children }) => <h6 className="mt-4 text-sm font-semibold text-slate-900 first:mt-0">{children}</h6>,
    p: ({ children }) => <p className="mt-3 leading-relaxed first:mt-0">{children}</p>,
    ul: ({ children }) => <ul className="mt-3 list-disc space-y-1 pl-6">{children}</ul>,
    ol: ({ children }) => <ol className="mt-3 list-decimal space-y-1 pl-6">{children}</ol>,
    blockquote: ({ children }) => (
        <blockquote className="mt-3 border-l-4 border-slate-200 pl-4 text-slate-600">{children}</blockquote>
    ),
    code: ({ children }) => (
        <code className="rounded bg-slate-100 px-1 py-0.5 font-mono text-[0.9em] text-slate-800">{children}</code>
    ),
    pre: ({ children }) => (
        <pre className="mt-3 overflow-x-auto rounded-lg bg-slate-100 p-3 text-sm">{children}</pre>
    ),
    // An unsafe URL comes back empty from safeUrl; leave the link without an href so it can't be followed.
    a: ({ href, children }) => (
        <a
            href={href || undefined}
            target="_blank"
            rel="noopener noreferrer"
            className="font-medium text-indigo-600 underline hover:text-indigo-800"
        >
            {children}
        </a>
    ),
    // Images could load from anywhere; show their alt text instead.
    img: ({ alt }) => <span>{alt}</span>,
    hr: () => <hr className="my-5 border-slate-200" />,
}

const previewElements = ['strong', 'em', 'code']

const previewComponents: Components = {
    strong: ({ children }) => <strong className="font-semibold text-slate-700">{children}</strong>,
    code: ({ children }) => (
        <code className="rounded bg-slate-100 px-1 font-mono text-[0.9em] text-slate-700">{children}</code>
    ),
}

/**
 * A one-paragraph preview of Markdown for cards and lists: keeps bold, italics and inline code, and
 * flattens everything else (headings, lists, links, quotes) to its text, so the result stays inline
 * and can be clamped. Links become plain text so they never compete with the card's own link.
 */
export function MarkdownPreview({ children }: { children: string }) {
    return (
        <Markdown skipHtml allowedElements={previewElements} unwrapDisallowed components={previewComponents}>
            {children}
        </Markdown>
    )
}

/**
 * Renders a course description as Markdown without raw HTML (001 FR-018, 007 FR-003). react-markdown
 * builds React elements and never sets inner HTML; `skipHtml` drops any HTML in the source.
 */
export function MarkdownContent({ children, className = '' }: MarkdownContentProps) {
    return (
        <div className={`text-sm text-slate-700 ${className}`}>
            <Markdown skipHtml urlTransform={safeUrl} components={components}>
                {children}
            </Markdown>
        </div>
    )
}
