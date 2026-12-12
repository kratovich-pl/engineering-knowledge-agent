import { describe, expect, it } from 'vitest'
import { readEvents } from './api'

const stream = (...chunks: string[]) =>
  new ReadableStream<Uint8Array<ArrayBuffer>>({
    start(controller) {
      for (const chunk of chunks) controller.enqueue(new TextEncoder().encode(chunk))
      controller.close()
    },
  })

describe('readEvents', () => {
  it('reads events split across chunks, with either line ending', async () => {
    const body = stream('event: text\ndata: {"te', 'xt":"Hi"}\n\nevent: done\r\ndata: {"status":"completed"}\r\n\r', '\n')

    const events = []
    for await (const event of readEvents(body)) events.push(event)

    expect(events).toEqual([
      { type: 'text', data: { text: 'Hi' } },
      { type: 'done', data: { status: 'completed' } },
    ])
  })
})
