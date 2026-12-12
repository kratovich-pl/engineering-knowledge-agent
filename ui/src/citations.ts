// Matches the sources an answer cites in square brackets with those the tools returned,
// by the same rule as the eval (CitationScorer): the same document, no part added.

export interface Source {
  source: string
  /** The passage, for document search. */
  text: string | null
}

const bracket = /\[(?!\s*[([\]])([^[\]]+)\](?!\()/g

const parts = (value: string) =>
  value
    .replace(/\s+/g, ' ')
    .toUpperCase()
    .split(',')
    .map((part) => part.trim())
    .filter(Boolean)

function names(citation: string[], source: string[]): boolean {
  if (citation.length === 0 || citation[0] !== source[0]) return false

  let next = 1
  return citation.slice(1).every((part) => {
    next = source.indexOf(part, next) + 1
    return next > 0
  })
}

/** The indexes of the sources a citation names; several passages may share a document and section. */
export function findSources(citation: string, sources: Source[]): number[] {
  const cited = parts(citation.trim().replace(/^source:\s*/i, ''))
  return sources.flatMap((s, i) => (names(cited, parts(s.source)) ? [i] : []))
}

/**
 * Turns every citation of a returned source into a Markdown link "#cite-0.1". A citation of anything else
 * stays as plain text, so it does not look verified.
 */
export function linkCitations(answer: string, sources: Source[]): string {
  return answer.replace(bracket, (whole, inner: string) => {
    const cited = inner.split(';').map((c) => c.trim()).filter(Boolean)
    const found = cited.map((c) => findSources(c, sources))
    if (found.every((f) => f.length === 0)) return whole

    return cited
      .map((c, i) => (found[i].length > 0 ? `[${c.replace(/^source:\s*/i, '')}](#cite-${found[i].join('.')})` : `[${c}]`))
      .join(' ')
  })
}
