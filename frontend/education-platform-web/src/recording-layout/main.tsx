import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'

import { RecordingLayout } from './RecordingLayout'

// Egress opens this page with `url` and `token` in the query string (research R6).
const params = new URLSearchParams(window.location.search)
const url = params.get('url')
const token = params.get('token')

const root = createRoot(document.getElementById('root')!)

if (url && token) {
    root.render(
        <StrictMode>
            <RecordingLayout url={url} token={token} />
        </StrictMode>,
    )
} else {
    console.error('Recording layout needs the url and token query parameters')
}
