import Markdown from 'react-markdown'
import { linkCitations, type Source } from './citations'

interface Props {
  text: string
  sources: Source[]
  onCite: (indexes: number[]) => void
}

export function Answer({ text, sources, onCite }: Props) {
  // The answer may repeat text from a document, so it gets no images and no links except citations:
  // either could send data to an address an injected instruction chose.
  return (
    <div className="answer">
      <Markdown
        disallowedElements={['img']}
        components={{
          a: ({ href, children }) =>
            href?.startsWith('#cite-') ? (
              <button type="button" className="cite" onClick={() => onCite(href.slice(6).split('.').map(Number))}>
                {children}
              </button>
            ) : (
              <span>
                {children} ({href})
              </span>
            ),
        }}
      >
        {linkCitations(text, sources)}
      </Markdown>
    </div>
  )
}
