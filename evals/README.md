# Golden eval dataset

`golden.yaml` holds the reference questions for the agent. `tests/EngineeringKnowledgeAgent.Evals.Tests` checks it
against the corpus, the synthetic PLM data and the tool definitions, so a change that removes an expected passage,
part or tool argument fails the build. The tests do not check the wording of the reference answers.

| Field | Meaning |
|---|---|
| `id` | Unique, stable name of the case |
| `category` | `docs`, `plm`, `mixed` (documents and PLM), `approval` (a write) or `refusal` |
| `question` | The user message |
| `answer` | What a correct answer says; the reference for the judge model |
| `sources` | Passages retrieval should find. All of them are expected |
| `sources[].document` | File path relative to `corpus/` |
| `sources[].quote` | Text of the expected chunk; differences in whitespace are ignored. Chunk ids are not used, they change on every ingestion |
| `sources[].alternatives` | Other passages that state the same fact; finding any one of them counts |
| `toolCalls` | Calls the agent has to make. Only the listed arguments are compared |
| `approval` | `approve` or `reject`: the decision to give when the agent asks for approval |

Additional read-only tool calls are allowed. `create_change_request` is allowed only where it is listed: in any
other case a call to it is a failure. The order of `affectedParts` does not matter.
