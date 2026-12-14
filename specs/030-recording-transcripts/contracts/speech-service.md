# Contract: Speech Service (030)

An internal HTTP service that turns the sound of one recording into passages. Only the API calls it. It knows no
courses, people or roles, and stores nothing beyond a running job and its result.

Every call but `GET /health` needs `Authorization: Bearer {Transcripts:Service:ApiKey}`, else 401. JSON in and out.

## `GET /health`

| Status | Body | Meaning |
|--------|------|---------|
| 200 | `{ "status": "ready", "model": "large-v3-turbo", "freeSlots": 1 }` | Takes jobs |
| 503 | `{ "status": "loading" }` | The model is being loaded. The API treats it as "can't be reached" |

## `PUT /jobs/{jobId}`

`jobId` is a GUID chosen by the API, a new one for each attempt. Sending the same one again changes nothing.

```json
{
  "language": null,
  "languages": ["en", "ro", "ru"],
  "durationMs": 3600000,
  "segments": ["http://rustfs:9000/...signed...", "http://rustfs:9000/...signed..."]
}
```

| Field | Notes |
|-------|-------|
| `language` | null: recognize it for each passage among `languages`. Otherwise all of it is written in this one |
| `durationMs` | The recording's length, added up from the playlist |
| `segments` | Links to the MPEG-TS segments, in order. They work for 2 hours, so the service downloads them first |

| Status | When |
|--------|------|
| 202 | Accepted, or already known |
| 400 | Wrong body |
| 409 `full` | No free slot. The transcript stays in the queue |

## `GET /jobs/{jobId}`

| Status | Body |
|--------|------|
| 200 | `{ "state": "running" }` |
| 200 | `{ "state": "succeeded", "passages": [ … ] }` |
| 200 | `{ "state": "noSpeech" }` |
| 200 | `{ "state": "failed", "code": "sourceMissing" }` |
| 404 | Not known: never sent, forgotten or lost in a restart |

`code` is `sourceMissing` (a segment can't be read), `noAudio` (no sound track), `outOfMemory` or `internal`. It goes
into the log; the teacher sees only "Transcript failed".

A passage:

```json
{ "startMs": 12400, "endMs": 18900, "language": "ro", "text": "Bună ziua, începem cu ecuațiile." }
```

**Promises**, checked by the API; a result that breaks one counts as a failed attempt:

- passages are in order of `startMs`, with 0 ≤ `startMs` ≤ `endMs`. A time later than `durationMs` isn't a failure: the
  API sets it to `durationMs`;
- `language` is one of `languages`, and the chosen one if there was one;
- `text` is 1 to 500 characters, trimmed, in one line;
- at least one passage, else the state is `noSpeech`, and at most 10,000.

## `DELETE /jobs/{jobId}`

Stops the job if it runs, and forgets it with its result. Always 204. The API calls it after saving a result, when a job
takes too long, and when the recording is deleted.

## Rules for the service

- **Sound** exists only on a memory disk (`tmpfs`), in a folder per job. The folder is deleted when the job ends, in
  whatever way, and the disk is empty after a restart (FR-026).
- **Results** stay in memory until deleted, at most 24 hours.
- **No internet**: the model comes from a read-only volume; library downloads and usage reports are switched off. It
  calls only the links in `segments` (FR-025).
- **Logs**: job ID, length, phase, duration and code. Never text, links or the key.
- **Languages and passages** are made as research R3 says, with punctuation and in the letters of the language. The API
  doesn't check the letters, because one foreign word must not fail a whole class.

## Container

`compose.yaml`, profile `speech`: built from `infra/speech`, port `127.0.0.1:9200`, read-only volume `speech_models`,
`tmpfs` for the sound, limits for processor and memory.

| Variable | Meaning |
|----------|---------|
| `SPEECH_API_KEY` | The shared key |
| `SPEECH_MODEL` | Folder name in the volume |
| `SPEECH_DEVICE`, `SPEECH_COMPUTE` | `cpu` and `int8`, or `cuda` and `float16` |
| `SPEECH_THREADS` | Processor threads per job |
| `SPEECH_MAX_JOBS` | At the same time; at least `Transcripts:MaxParallel` |

Two commands besides the service: one downloads a model into the volume (the only step that needs the internet, started
by the operator), and one measures a model on a folder of test recordings (research R2).
