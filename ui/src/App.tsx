import { useEffect, useReducer, useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import { Answer } from './Answer'
import * as api from './api'
import { chatReducer, emptyChat, uncertainWrite, type ToolRun } from './chat'

export default function App() {
  const [chat, dispatch] = useReducer(chatReducer, emptyChat)
  const [draft, setDraft] = useState('')
  const [cited, setCited] = useState<number[]>([])
  const [decisions, setDecisions] = useState<Record<string, boolean>>({})
  const conversation = useRef<string | null>(null)
  const run = useRef(new AbortController())
  const end = useRef<HTMLDivElement>(null)

  useEffect(() => {
    end.current?.scrollIntoView({ block: 'end' })
  }, [chat.turns, chat.approvals])

  async function stream(start: (signal: AbortSignal) => Promise<AsyncGenerator<api.ChatEvent>>, write: boolean) {
    const { signal } = run.current
    try {
      let finished = false
      for await (const event of await start(signal)) {
        if (signal.aborted) return
        finished ||= event.type === 'done'
        dispatch({ type: 'event', event })
      }

      if (!finished && !signal.aborted) throw new Error('The answer stopped before it was complete.')
    } catch (error) {
      if (signal.aborted) return

      const gone = error instanceof api.ApiError && error.status === 404
      if (gone) conversation.current = null
      const message = write ? uncertainWrite : error instanceof Error ? error.message : String(error)
      dispatch({ type: 'failed', message, closed: write || gone })
    }
  }

  function ask(event?: FormEvent) {
    event?.preventDefault()
    const message = draft.trim()
    if (!message || chat.busy || chat.closed || chat.approvals.length > 0) return

    setDraft('')
    dispatch({ type: 'ask', text: message })
    void stream(async (signal) => {
      conversation.current ??= await api.createConversation(signal)
      return api.sendMessage(conversation.current, message, signal)
    }, false)
  }

  // The API takes the decisions on all pending requests at once.
  function decide(requestId: string, approved: boolean) {
    const next = { ...decisions, [requestId]: approved }
    if (chat.approvals.some((a) => !(a.requestId in next))) {
      setDecisions(next)
      return
    }

    const answers = chat.approvals.map((a) => ({ requestId: a.requestId, approved: next[a.requestId] }))
    const write = answers.some((a) => a.approved)
    setDecisions({})
    dispatch({ type: 'decide', approved: write })
    void stream((signal) => api.sendDecisions(conversation.current!, answers, signal), write)
  }

  function reset() {
    run.current.abort()
    run.current = new AbortController()
    if (conversation.current) api.deleteConversation(conversation.current)
    conversation.current = null
    setCited([])
    setDecisions({})
    dispatch({ type: 'reset' })
  }

  function onKeyDown(event: KeyboardEvent) {
    if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault()
      ask()
    }
  }

  return (
    <div className={cited.length > 0 ? 'layout with-source' : 'layout'}>
      <main>
        <header>
          <h1>Engineering Knowledge Agent</h1>
          <button type="button" onClick={reset} disabled={chat.turns.length === 0}>
            New chat
          </button>
        </header>

        <div className="turns">
          {chat.turns.length === 0 && (
            <p className="hint">Ask about the technical documentation, parts, BOMs or change requests.</p>
          )}
          {chat.turns.map((turn, i) =>
            turn.role === 'user' ? (
              <p key={i} className="user">
                {turn.text}
              </p>
            ) : (
              <section key={i} className="assistant">
                {turn.parts.map((part, j) =>
                  part.kind === 'text' ? (
                    <Answer key={j} text={part.text} sources={chat.sources} onCite={setCited} />
                  ) : (
                    <Tool key={part.tool.callId} tool={part.tool} />
                  ),
                )}
                {turn.error && (
                  <p className="error" role="alert">
                    {turn.error}
                  </p>
                )}
              </section>
            ),
          )}

          {chat.approvals.map((approval) => (
            <section key={approval.requestId} className="approval">
              <h2>Approval needed: {approval.name}</h2>
              <p>Requested by {approval.requestedBy}. Nothing is written until you approve.</p>
              <pre>{JSON.stringify(approval.arguments, null, 2)}</pre>
              {approval.requestId in decisions ? (
                <p>{decisions[approval.requestId] ? 'Will be approved' : 'Will be rejected'}</p>
              ) : (
                <div className="buttons">
                  <button type="button" className="primary" onClick={() => decide(approval.requestId, true)}>
                    Approve
                  </button>
                  <button type="button" onClick={() => decide(approval.requestId, false)}>
                    Reject
                  </button>
                </div>
              )}
            </section>
          ))}

          {chat.busy && <p className="hint">Working…</p>}
          <div ref={end} />
        </div>

        {chat.closed ? (
          <p className="hint">This conversation cannot be continued. Start a new chat.</p>
        ) : (
          <form onSubmit={ask}>
            <textarea
              aria-label="Message"
              placeholder="Ask a question"
              rows={2}
              maxLength={8000}
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              onKeyDown={onKeyDown}
            />
            <button type="submit" className="primary" disabled={!draft.trim() || chat.busy || chat.approvals.length > 0}>
              Send
            </button>
          </form>
        )}
      </main>

      {cited.length > 0 && (
        <aside aria-label="Source">
          <button type="button" onClick={() => setCited([])}>
            Close
          </button>
          {cited.map((index) => (
            <article key={index}>
              <h2>{chat.sources[index]?.source}</h2>
              <p className="passage">{chat.sources[index]?.text ?? 'From the PLM system.'}</p>
            </article>
          ))}
        </aside>
      )}
    </div>
  )
}

function Tool({ tool }: { tool: ToolRun }) {
  return (
    <details className={`tool ${tool.status}`}>
      <summary>
        <code>{tool.name}</code> <span>{tool.status}</span>
      </summary>
      {tool.arguments && <pre>{JSON.stringify(tool.arguments, null, 2)}</pre>}
      {tool.error && <p className="error">{tool.error}</p>}
    </details>
  )
}
