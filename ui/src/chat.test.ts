import { describe, expect, it } from 'vitest'
import type { ChatEvent } from './api'
import { chatReducer, emptyChat, type Action, type ChatState } from './chat'

const events = (...list: ChatEvent[]): Action[] => list.map((event) => ({ type: 'event', event }))
const reduce = (actions: Action[], state: ChatState = emptyChat) => actions.reduce(chatReducer, state)

const waiting = reduce([
  { type: 'ask', text: 'Raise a change request.' },
  ...events(
    {
      type: 'approval_request',
      data: { requestId: 'r1', callId: 'c1', name: 'create_change_request', arguments: {}, requestedBy: 'e' },
    },
    { type: 'done', data: { status: 'awaiting_approval' } },
  ),
])

describe('chatReducer', () => {
  it('shows a rejected call, which has no tool_call event', () => {
    const state = reduce(
      [
        { type: 'decide', approved: false },
        ...events(
          { type: 'tool_result', data: { callId: 'c1', name: 'create_change_request', status: 'rejected', error: null } },
          { type: 'text', data: { text: 'Not ' } },
          { type: 'text', data: { text: 'created.' } },
          { type: 'done', data: { status: 'completed' } },
        ),
      ],
      waiting,
    )

    expect(state.approvals).toEqual([])
    expect(state.turns[1]).toMatchObject({
      parts: [{ kind: 'tool', tool: { status: 'rejected' } }, { kind: 'text', text: 'Not created.' }],
    })
    expect(state.closed).toBe(false)
  })

  it('closes the conversation when a run fails after an approval', () => {
    const state = reduce(
      [{ type: 'decide', approved: true }, ...events({ type: 'done', data: { status: 'failed' } })],
      waiting,
    )

    expect(state.closed).toBe(true)
  })
})
