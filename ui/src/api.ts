// Client of the chat API (see "Chat API" in the repository README).

export type Args = Record<string, unknown> | null

export type ChatEvent =
  | { type: 'text'; data: { text: string } }
  | { type: 'tool_call'; data: { callId: string; name: string; arguments: Args } }
  | { type: 'tool_result'; data: { callId: string; name: string | null; status: ToolStatus; error: string | null } }
  | { type: 'citation'; data: { callId: string; source: string; text: string | null } }
  | { type: 'approval_request'; data: ApprovalRequest }
  | { type: 'error'; data: { message: string } }
  | { type: 'done'; data: { status: 'completed' | 'awaiting_approval' | 'failed' } }

export type ToolStatus = 'ok' | 'error' | 'rejected'

export interface ApprovalRequest {
  requestId: string
  callId: string
  name: string
  arguments: Args
  requestedBy: string
}

export interface Decision {
  requestId: string
  approved: boolean
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

/** Reads a stream of server-sent events with JSON data. */
export async function* readEvents(body: ReadableStream<Uint8Array<ArrayBuffer>>): AsyncGenerator<ChatEvent> {
  const reader = body.pipeThrough(new TextDecoderStream()).getReader()
  let buffer = ''
  try {
    for (;;) {
      const { value, done } = await reader.read()
      if (done) return

      buffer += value
      const blocks = buffer.split(/\r?\n\r?\n/)
      buffer = blocks.pop() ?? ''
      for (const block of blocks) {
        const event = parseBlock(block)
        if (event) yield event
      }
    }
  } finally {
    await reader.cancel().catch(() => {})
  }
}

function parseBlock(block: string): ChatEvent | null {
  let type = ''
  const data: string[] = []
  for (const line of block.split(/\r?\n/)) {
    if (line.startsWith('event:')) type = line.slice(6).trim()
    else if (line.startsWith('data:')) data.push(line.slice(5).replace(/^ /, ''))
  }

  return type && data.length > 0 ? ({ type, data: JSON.parse(data.join('\n')) } as ChatEvent) : null
}

async function post(path: string, body?: unknown, signal?: AbortSignal): Promise<Response> {
  const response = await fetch(`/api/conversations${path}`, {
    method: 'POST',
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  })
  if (response.ok) return response

  const problem = (await response.json().catch(() => null)) as { detail?: string } | null
  const fallback =
    response.status === 404
      ? 'The server no longer has this conversation. Start a new one.'
      : `The chat API answered with status ${response.status}. Is it running?`
  throw new ApiError(response.status, problem?.detail ?? fallback)
}

export async function createConversation(signal?: AbortSignal): Promise<string> {
  const response = await post('', undefined, signal)
  return ((await response.json()) as { conversationId: string }).conversationId
}

export async function sendMessage(id: string, message: string, signal?: AbortSignal) {
  return readEvents((await post(`/${id}/messages`, { message }, signal)).body!)
}

export async function sendDecisions(id: string, decisions: Decision[], signal?: AbortSignal) {
  return readEvents((await post(`/${id}/approvals`, { decisions }, signal)).body!)
}

export function deleteConversation(id: string): void {
  void fetch(`/api/conversations/${id}`, { method: 'DELETE' }).catch(() => {})
}
