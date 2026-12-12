import { describe, expect, it } from 'vitest'
import { linkCitations } from './citations'

const sources = [
  { source: 'DOC-40003 rev A, Procedure', text: 'one' },
  { source: 'DOC-40003 rev A, Procedure', text: 'two' },
  { source: 'PLM part PUR-30088', text: null },
]

describe('linkCitations', () => {
  it('links a returned source to all of its passages', () => {
    expect(linkCitations('95 Nm [DOC-40003 rev A, Procedure].', sources)).toBe(
      '95 Nm [DOC-40003 rev A, Procedure](#cite-0.1).',
    )
  })

  it('accepts a shortened citation, a label and several sources in one bracket', () => {
    expect(linkCitations('[source: PLM part PUR-30088; DOC-40003 rev A]', sources)).toBe(
      '[PLM part PUR-30088](#cite-2) [DOC-40003 rev A](#cite-0.1)',
    )
  })

  it('leaves a citation no tool returned as text', () => {
    const answer = 'See [DOC-99999 rev A] and [DOC-40003 rev A, Other] or [a link](http://example.test).'

    expect(linkCitations(answer, sources)).toBe(answer)
  })
})
