// The state of one conversation, built from the events of the API.
import type { ApprovalRequest, Args, ChatEvent, ToolStatus } from './api'
import type { Source } from './citations'

export interface ToolRun {
  callId: string
  name: string
  arguments: Args
  status: ToolStatus | 'running'
  error: string | null
}

export type Part = { kind: 'text'; text: string } | { kind: 'tool'; tool: ToolRun }

export type Turn =
  | { role: 'user'; text: string }
  | { role: 'assistant'; parts: Part[]; error: string | null }

export interface ChatState {
  turns: Turn[]
  sources: Source[]
  approvals: ApprovalRequest[]
  busy: boolean
  /** Set when the conversation cannot be continued. */
  closed: boolean
  /** Whether the current run carries an approved write. */
  approvedWrite: boolean
}

export const emptyChat: ChatState = {
  turns: [],
  sources: [],
  approvals: [],
  busy: false,
  closed: false,
  approvedWrite: false,
}

export type Action =
  | { type: 'ask'; text: string }
  | { type: 'decide'; approved: boolean }
  | { type: 'event'; event: ChatEvent }
  | { type: 'failed'; message: string; closed: boolean }
  | { type: 'reset' }

export const uncertainWrite =
  'The connection was lost after an approval. Check the PLM system before raising the request again.'

export function chatReducer(state: ChatState, action: Action): ChatState {
  switch (action.type) {
    case 'reset':
      return emptyChat
    case 'ask':
      return {
        ...state,
        busy: true,
        approvedWrite: false,
        turns: [...state.turns, { role: 'user', text: action.text }, { role: 'assistant', parts: [], error: null }],
      }
    case 'decide':
      // The answer to an approval continues the same turn.
      return { ...state, busy: true, approvals: [], approvedWrite: action.approved }
    case 'failed':
      return {
        ...updateAnswer(state, (parts) => parts, action.message),
        busy: false,
        closed: state.closed || action.closed,
      }
    case 'event':
      return applyEvent(state, action.event)
  }
}

function applyEvent(state: ChatState, event: ChatEvent): ChatState {
  switch (event.type) {
    case 'text':
      return updateAnswer(state, (parts) => {
        const last = parts.at(-1)
        return last?.kind === 'text'
          ? [...parts.slice(0, -1), { kind: 'text', text: last.text + event.data.text }]
          : [...parts, { kind: 'text', text: event.data.text }]
      })
    case 'tool_call':
      return updateAnswer(state, (parts) =>
        putTool(parts, {
          callId: event.data.callId,
          name: event.data.name,
          arguments: event.data.arguments,
          status: 'running',
          error: null,
        }),
      )
    case 'tool_result': {
      const { callId, name, status, error } = event.data
      return updateAnswer(state, (parts) => {
        const known = parts.flatMap((p) => (p.kind === 'tool' && p.tool.callId === callId ? [p.tool] : []))[0]
        // A rejected call is not announced by a tool_call event.
        return putTool(parts, { callId, name: known?.name ?? name ?? 'tool', arguments: known?.arguments ?? null, status, error })
      })
    }
    case 'citation': {
      const { source, text } = event.data
      return state.sources.some((s) => s.source === source && s.text === text)
        ? state
        : { ...state, sources: [...state.sources, { source, text }] }
    }
    case 'approval_request':
      return { ...state, approvals: [...state.approvals, event.data] }
    case 'error':
      return updateAnswer(state, (parts) => parts, event.data.message)
    case 'done':
      return {
        ...state,
        busy: false,
        // The server drops a conversation whose run failed after an approved write.
        closed: state.closed || (event.data.status === 'failed' && state.approvedWrite),
      }
  }
}

function putTool(parts: Part[], tool: ToolRun): Part[] {
  const index = parts.findIndex((p) => p.kind === 'tool' && p.tool.callId === tool.callId)
  const part: Part = { kind: 'tool', tool }
  return index < 0 ? [...parts, part] : parts.with(index, part)
}

function updateAnswer(state: ChatState, update: (parts: Part[]) => Part[], error?: string): ChatState {
  const last = state.turns.at(-1)
  if (last?.role !== 'assistant') return state

  return {
    ...state,
    turns: [...state.turns.slice(0, -1), { ...last, parts: update(last.parts), error: error ?? last.error }],
  }
}
