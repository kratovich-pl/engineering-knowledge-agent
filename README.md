# Engineering Knowledge Agent

An AI assistant for manufacturing engineers, built on **.NET 10** and **Microsoft Agent Framework**.
It answers questions over technical documentation (RAG with source citations) and works with product data — parts, BOMs, where-used and change requests — through a PLM-style OData API.

The backend works end to end: ingestion, search, the agent with human approval of writes, the chat API, telemetry and
evals, including the retrieval eval in CI. It is used from a web chat, the console or over HTTP. See the
[project board](https://github.com/users/kratovich-pl/projects/2).

![Demo: a question answered from PLM data and documents with citations, then a change request created after approval](docs/demo.gif)

*The web UI with the local model (`qwen3.5:9b`), with waiting for the model sped up. The local model does not always
choose the right tools; this is a run where it did (see [Eval results](#eval-results)).*

## Features

- **RAG pipeline**: PDF/Markdown ingestion → chunking → embeddings → vector search in SQL Server 2025, with citations
- **Tool-calling agent** (Microsoft Agent Framework): `search_docs`, `get_part`, `get_bom`, `where_used`, `create_change_request`
- **Mock PLM API**: ASP.NET Core + SQL Server, OData endpoints, synthetic data
- **Human-in-the-loop**: write operations require explicit human approval
- **Web UI**: React/TypeScript chat with streaming, clickable citations, tool calls and approve/reject buttons
- **Chat API**: streaming answers, tool calls, citations and approval requests as server-sent events
- **Evals**: retrieval, tool calls and citations checked in code, groundedness and correctness by an LLM judge; quality gates for CI
- **Observability**: OpenTelemetry → Grafana: latency, tokens, cost, tool calls
- **Local or cloud model**: runs on Ollama without any API key; Claude by configuration
- **One command**: Docker Compose runs the whole application, with schema, seed data and ingestion on first start

Not done yet:

- Optional: Azure Container Apps with Terraform ([#21](https://github.com/kratovich-pl/engineering-knowledge-agent/issues/21))

## Architecture

```mermaid
flowchart LR
    user([Engineer]) --> chat[Console chat]
    user --> web[Web UI<br/>React]
    web --> api[Chat API, SSE]
    chat --> agent[Agent<br/>Microsoft Agent Framework]
    api --> agent
    agent --> model[Chat model<br/>Ollama or Claude]
    agent -- search_docs --> rag[Retrieval]
    agent -- "PLM tools (writes need approval)" --> plm[PLM API, OData]
    ingest[Ingestion CLI] --> rag
    corpus[(Documents<br/>PDF, Markdown)] --> ingest
    rag --> embed[Embedding model<br/>Ollama]
    rag --> sql[(SQL Server 2025<br/>vectors and PLM data)]
    plm --> sql
```

## Eval results

47 cases, judge `claude-sonnet-5-5` for both agents, one run each on 2026-12-12:

| Metric | `qwen3.5:9b` (local, default) | `claude-sonnet-5-5` |
|---|---|---|
| Answer correctness | 78.7 % | 100 % |
| Groundedness | 95.7 % | 100 % |
| Tool-call correctness | 91.5 % | 100 % |
| Citations of a returned source | 100 % | 100 % |
| Latency per case, mean / p95 | 4.7 / 9.2 s | 3.9 / 6.5 s |
| Agent cost for the run | $0 | about $0.74 |

Retrieval recall@5 is 84 % in both, as it does not depend on the chat model. The Claude agent is graded by its own
model, so its scores may be favourable. These runs were made on a developer machine. [Evaluation results](docs/evaluation.md) has the failure analysis and limits.

## Design decisions & trade-offs

Decisions are recorded as [architecture decision records](docs/adr/):

- [ADR 0001 — Vector store and embedding model](docs/adr/0001-vector-store-and-embedding-model.md): SQL Server 2025 `VECTOR` with exact search instead of a separate vector database; a local embedding model through Ollama so the project runs without any API key; estimated cost per question (in the eval run, `claude-sonnet-5-5` cost about $0.016 per question).
- [ADR 0002 — Chat model](docs/adr/0002-chat-model.md): a local model by default, Claude by configuration.

### Chunking by document structure

Manuals and handbooks are organised in sections, and an answer has to cite where it comes from. So a chunk never crosses
a top-level section and is made of whole paragraphs, which keeps the citation (section and pages) accurate. Size and
overlap are settings; see [Ingestion](#ingestion). Other chunking strategies have not been compared by the evals.

### An agent, not a fixed pipeline

A fixed retrieve-then-answer pipeline covers questions about documents only. Here a question may need the PLM data, the
documents or both (from a change request to the procedures for its affected parts), so the model chooses the tools and
can search again with its own query. In the eval run, the question used as a search query missed the expected passage
in 4 of 25 cases with sources, and Claude still answered those correctly. The price is that the path varies between
runs and the local model sometimes stops searching too early, so tool calls are part of the evals.

### Guardrails

| Risk | Guardrail |
|---|---|
| Unwanted writes | One write tool, which the framework runs only after a human [approves](#human-approval-of-writes) the exact arguments |
| Runaway tool loop | At most 8 tool rounds per question |
| Large tool results | The PLM API returns at most 100 entities per page; search returns at most 20 passages |
| Made-up facts and citations | The instructions require tool results and their sources; the evals check both, nothing checks them at run time |
| Prompt injection in documents | The instructions treat tool text as data. This is not a guarantee, which is why writes need approval |

There is no authentication: the services are meant to run on localhost.

### Fine-tuning

Not used. The facts live in documents and PLM data that change and must be cited, which retrieval and tools handle
without retraining. Fine-tuning would be worth considering if a small local model still chose tools badly after better
instructions and search, and there were enough reviewed examples to train on and the evals to show the gain.

## Run everything

Needs only Docker with Compose.

```bash
cp .env.example .env   # set MSSQL_SA_PASSWORD
docker compose --profile app --profile observability up -d --build --wait
```

Then open the chat on http://localhost:8080 and Grafana on http://localhost:3000. The first start builds the images,
downloads the models (about 7 GB), creates and seeds the database and ingests the corpus, so it takes a while; later
starts skip what is already there. Only the UI and Grafana are meant for the browser: the APIs have no authentication,
and the chat API is not published at all.

The Ollama container has no GPU access configured, which makes the local chat model slow. Either set `OLLAMA_URL` in
`.env` to a native Ollama (and another `OLLAMA_PORT`, as the container still starts), or use Claude with the
`AGENT_CHAT_*` settings there. Stop with `docker compose --profile app --profile observability down`.

## Getting started (development)

The services can also run on the host with `dotnet run`, with only the dependencies in Docker.

**Prerequisites:** .NET 10 SDK, Docker Desktop; Node.js 24 or newer for the web UI.

If Ollama already runs natively on port 11434, either start only the database (`docker compose up -d --wait sqlserver`) and run `ollama pull qwen3-embedding:0.6b`, or set another `OLLAMA_PORT` in `.env` and point `Rag__Embeddings__Endpoint` at it.

```bash
cp .env.example .env          # set MSSQL_SA_PASSWORD
docker compose up -d --wait   # SQL Server 2025 and Ollama
docker compose run --rm ollama-pull   # once: downloads the embedding model (about 0.6 GB)
dotnet tool restore           # dotnet-ef
dotnet build
dotnet test                   # schema tests start their own SQL Server container (Testcontainers)

# Connection string for the PLM API (kept in user secrets, not in the repo)
dotnet user-secrets set ConnectionStrings:Plm "Server=localhost,1433;Database=Plm;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True" --project src/EngineeringKnowledgeAgent.PlmApi
dotnet ef database update --project src/EngineeringKnowledgeAgent.PlmApi   # also seeds an empty database

dotnet run --project src/EngineeringKnowledgeAgent.PlmApi   # http://localhost:5232/health

# Ingest the document corpus (parse, chunk, embed, store in the `rag` schema of the same database)
dotnet user-secrets set ConnectionStrings:Rag "<same connection string as above>" --project src/EngineeringKnowledgeAgent.Ingestion
dotnet run --project src/EngineeringKnowledgeAgent.Ingestion -- corpus
```

## Ingestion

`load → parse → chunk → embed → store`, as a CLI over one folder (`[folder] [--prune]`).

- **Parsing:** Markdown keeps the heading path of every paragraph and reads the YAML front matter (document number, revision, part numbers). PDF text is extracted page by page; the running header of the handbooks becomes the section, page footers, blank pages and tables of contents are dropped.
- **Chunking:** a chunk never crosses a top-level section; whole paragraphs are packed up to `Rag:Chunking:MaxTokens` (500, estimated as 4 characters per token) with `OverlapTokens` (80) of overlap. Oversized tables repeat their header row.
- **Idempotent:** a file is processed again only if its content, the chunking settings or the embedding model changed. `--prune` removes documents whose file is gone.
- **Citations:** each chunk stores its section and, for PDFs, the page range (page of the file, not the printed page number).

## Search

`DocumentSearch.SearchAsync(query, filter, top)` is the retrieval API of the agent.

- **Exact vector search** (cosine) in SQL Server, 5 passages by default and at most 20.
- **Filters:** part numbers (any of them), document number and document type, as ordinary SQL conditions. The handbooks list no parts, so a part filter returns product documents only.
- **Citations:** every passage carries the document (path, title, number, revision), section, page range and chunk id.
- Hybrid keyword search and re-ranking are not included. Recall@5 is 84 % ([evaluation](docs/evaluation.md)); they are the next thing to try.

Try it from the command line:

```bash
dotnet run --project src/EngineeringKnowledgeAgent.Ingestion -- search "How do I replace the mechanical seal?" --part PUR-30088 --top 3
```

## Agent

A Microsoft Agent Framework agent with four read-only tools — `search_docs`, `get_part`, `get_bom`, `where_used` — and one write tool, `create_change_request`. It is told to answer only from tool results, to cite their source and to treat their text as data. One question can take at most 8 tool rounds; the conversation is kept in the agent session.

Run it in the console (the PLM API must be running and the corpus ingested):

```bash
ollama pull qwen3.5:9b   # about 6.6 GB; or: docker compose exec ollama ollama pull qwen3.5:9b
dotnet user-secrets set ConnectionStrings:Rag "<same connection string as above>" --project src/EngineeringKnowledgeAgent.Chat
dotnet run --project src/EngineeringKnowledgeAgent.Chat
```

The Ollama container in Docker Compose has no GPU access configured, so for the chat model a native Ollama is much faster.

### Human approval of writes

`create_change_request` is an `ApprovalRequiredAIFunction`: the framework does not invoke it when the model asks for it. The run ends with an approval request instead, and the tool runs only if the client answers it with an approval in the same session. The console chat shows every argument and asks `Approve? [y/N]`; anything but `y`/`yes`, or redirected input, rejects. Affected parts are given with their revisions, so what is approved is what is sent. Arguments that are bound to fail (a missing or unknown revision, an unknown priority) are checked first: nobody is asked about such a call, it is refused back to the model with the reason, and the model can correct it up to three times in a row. The requester comes from configuration (`Agent:Plm:RequestedBy`), not from the model.

To use **Claude** instead (see [ADR 0002](docs/adr/0002-chat-model.md)):

```bash
dotnet user-secrets set Agent:Chat:Provider Anthropic --project src/EngineeringKnowledgeAgent.Chat
dotnet user-secrets set Agent:Chat:Model claude-opus-5-5 --project src/EngineeringKnowledgeAgent.Chat
dotnet user-secrets set Agent:Chat:ApiKey "<your API key>" --project src/EngineeringKnowledgeAgent.Chat
```

## Chat API

HTTP access to the agent for the UI, on http://localhost:5233. It needs what the console chat needs, with its own user secrets:

```bash
dotnet user-secrets set ConnectionStrings:Rag "<same connection string as above>" --project src/EngineeringKnowledgeAgent.Api
dotnet run --project src/EngineeringKnowledgeAgent.Api
```

To use Claude, set the same `Agent:Chat` secrets for this project as for the console chat.

| Endpoint | |
|---|---|
| `POST /api/conversations` | Starts a conversation: `{ "conversationId": "..." }` |
| `POST /api/conversations/{id}/messages` | `{ "message": "..." }`; answers with a stream of events |
| `POST /api/conversations/{id}/approvals` | `{ "decisions": [{ "requestId": "...", "approved": true }] }`; answers with a stream of events |
| `DELETE /api/conversations/{id}` | Forgets the conversation |

Both streams are server-sent events with JSON data:

| Event | Data |
|---|---|
| `text` | `text`: the next piece of the answer |
| `tool_call` | `callId`, `name`, `arguments` |
| `tool_result` | `callId`, `name`, `status` (`ok`, `error`, `rejected`), `error` |
| `citation` | `callId`, `source` as cited in the answer, `text` of the passage for document search |
| `approval_request` | `requestId`, `callId`, `name`, `arguments`, `requestedBy` |
| `error` | `message` |
| `done` | Always last. `status`: `completed`, `awaiting_approval`, `failed` |

- The server keeps the pending call: a client only sends yes or no, for every pending request at once, and each answer counts once. Until then new messages get `409 Conflict`.
- If a run fails after an approval, the conversation is dropped, so the approval cannot be used again. Check the PLM system before retrying.
- Conversations live in memory (at most 100; a restart forgets them).
- There is **no authentication**: whoever reaches the API can approve writes. Keep it on localhost; there is no CORS, so a UI in development goes through a proxy.

## Web UI

A React chat over the chat API, in [`ui/`](ui/). Start the PLM API and the chat API, then:

```bash
cd ui
npm ci
npm run dev   # http://localhost:5173
```

- The answer streams in; each tool call is shown with its arguments and outcome.
- A citation of a source that a tool returned is a button that opens the passage. A citation of anything else stays
  plain text.
- A write waits under the conversation with all its arguments until you choose **Approve** or **Reject**.
- Answers are rendered as Markdown without images or links, so text copied from a document cannot make the browser
  call an outside address.

The development server listens on localhost and proxies `/api` to http://localhost:5233 (`CHAT_API_URL` changes
that). `npm run lint`, `npm test` and `npm run build` are what CI runs.

## Observability

The PLM API, the chat API and the console chat emit OpenTelemetry traces, metrics and logs. They are exported over OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (the other standard `OTEL_*` settings apply too); without it nothing is sent.

The local stack is an OpenTelemetry Collector that feeds Tempo (traces), Prometheus (metrics) and Loki (logs), with Grafana on top:

```bash
docker compose --profile observability up -d
```

Then set the endpoint in every terminal that runs a service, before `dotnet run`:

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"
$env:OTEL_METRIC_EXPORT_INTERVAL = "5000"   # optional: metrics every 5 s instead of every minute
dotnet run --project src/EngineeringKnowledgeAgent.Api
```

Grafana on http://localhost:3000 opens the provisioned dashboard: latency, tokens, cost, tool calls, approvals, errors and recent agent runs (click a trace ID and choose **Show trace** to see its spans and logs below the table). It needs no sign-in, so its port and the OTLP ports are bound to localhost only. Data lasts as long as the containers. Change `GRAFANA_PORT`, `OTLP_GRPC_PORT` or `OTLP_HTTP_PORT` in `.env` if a port is taken.

One question is one trace: HTTP request → `invoke_agent` → model calls (`chat`) and `execute_tool` → `embeddings` and `vector_search` → SQL, or HTTP to the PLM API and its SQL.

| Metric | |
|---|---|
| `http.server.request.duration` | Latency of requests (built into ASP.NET Core) |
| `gen_ai.client.operation.duration`, `gen_ai.client.token.usage` | Latency and input/output tokens of model and embedding calls |
| `agent.tool.calls`, `agent.tool.duration` | Tool calls by tool and outcome |
| `agent.tool.approvals` | Approved and rejected write calls |
| `agent.cost` | Estimated USD of chat model calls |

The cost uses the list prices in `Agent:Pricing:{model}` (USD per million input and output tokens). A model without a price, such as the local one, adds nothing; prompt caching discounts are not considered.

Prompts, answers, tool arguments and results are not recorded in traces or metrics.

## PLM data model

| Entity | Key | Notes |
|---|---|---|
| `Part` | `Number` + `Revision` (unique) | Each revision is its own row. Type: Assembly / Manufactured / Purchased. Lifecycle: InWork → InReview → Released → Obsolete |
| `BomLine` | `ParentPartId` + `FindNumber` (unique) | Single-level parent → child link with quantity; multi-level BOMs are chains of lines. Quantity > 0, no self-reference, parts used in a BOM cannot be deleted |
| `Document` | `Number` + `Revision` (unique) | Metadata only; `SourcePath` points to the file in the RAG corpus. Many-to-many with parts |
| `ChangeRequest` | `Number` (unique) | Status, priority, requester; affected parts are many-to-many |

Enums are stored as strings. Migrations live in `src/EngineeringKnowledgeAgent.PlmApi/Data/Migrations`.

### Synthetic product data

`Data/Seed/PlmSeedData.cs` builds a deterministic catalog (no randomness, no clock — every run yields identical data), seeded into an empty database after migrations via EF Core `UseSeeding`:

- **Products:** booster pump skid BPS-2x4 (5 BOM levels: skid → pump unit → pump → rotating assembly → impeller), belt conveyor BC-500 with its control box, and a pump spare-parts kit
- **Shared components** for where-used: fasteners, bearings, levelling feet, operator-panel devices, mechanical seal used across products
- **Standard-parts library:** ISO 4017 / 4762 screws, ISO 4032 nuts, ISO 7089 washers
- **Revision history:** obsolete revisions behind released ones, and in-work next revisions linked to open change requests
- **12 change requests** across all statuses, each with a short engineering rationale
- **13 documents:** the metadata of `corpus/synthetic`, linked to the released revision of their parts

About 200 parts, 150 BOM lines. Part numbers: `ASM-1xxxx` assemblies, `MFG-2xxxx` manufactured, `PUR-3xxxx` purchased.

## PLM API (OData)

OData v4 under `/odata` ([`$metadata`](http://localhost:5232/odata/$metadata)); in Development an OpenAPI 3.1 document generated from the same model is served at `/openapi/v1.json`.

| Endpoint | |
|---|---|
| `GET /odata/Parts`, `/BomLines`, `/ChangeRequests`, `/Documents` (and `({id})`) | `$filter`, `$select`, `$expand`, `$orderby`, `$count`, `$top`/`$skip` |
| `GET /odata/Parts({id})/WhereUsed()` | Multi-level where-used: every BOM line above the part, with `Level` (1 = direct parent) |
| `POST /odata/ChangeRequests` | Creates a change request in status `New`; the server assigns `Number` and dates |

```http
GET /odata/Parts?$filter=State eq 'Released' and contains(Name,'bearing')&$select=Id,Number,Revision,Name
GET /odata/Parts(42)?$expand=BomLines($orderby=FindNumber;$expand=Child($select=Number,Name))
GET /odata/Parts(42)/WhereUsed()?$filter=Level eq 1
POST /odata/ChangeRequests
{ "Title": "Replace bearing supplier", "Priority": "High", "RequestedBy": "engineer@example.com",
  "AffectedParts@odata.bind": ["Parts(42)"] }
```

- **Built for an LLM caller:** enum values are plain strings (`State eq 'released'`, case-insensitive) and functions need no namespace prefix. Responses are paged at 100 entities and `$top` above 100 is rejected, so a tool call cannot pull the whole catalog into the context window.
- **Read-only master data:** parts, BOM lines and documents cannot be written through the API; change requests can only be created. The OData Capabilities annotations in `$metadata` (and so the OpenAPI document) say exactly that.
- **No approval in the API:** like a real PLM, the API trusts its caller. Human-in-the-loop approval for `create_change_request` lives in the agent.

## Golden eval dataset

[`evals/golden.yaml`](evals/golden.yaml) holds the reference questions about the documentation, the PLM data and both
together, plus writes that need approval and requests that must be refused. Each case names the passages retrieval
should find and the tool calls the agent should make; [`evals/README.md`](evals/README.md) describes the format.
The tests check the expected passages, parts and tool arguments against the corpus, the seed data and the tools.

## Running the evals

The runner asks the agent every question of the dataset and measures:

| Metric | How |
|---|---|
| Retrieval hit rate, recall@k | Search with the question as query; which expected passages are among the top k |
| Tool-call correctness | The expected calls were made with the listed arguments, and no other write |
| Groundedness, answer correctness | A judge model compares the answer with the tool results and the reference answer |
| Citation accuracy | Checked in code: each source the answer cites in brackets was returned by a tool |
| Latency, tokens, cost | Per case and per run, at the list prices in `Agent:Pricing` |

It needs what the console chat needs (the PLM API running, the corpus ingested), with its own user secrets:

```bash
dotnet user-secrets set ConnectionStrings:Rag "<same connection string as above>" --project src/EngineeringKnowledgeAgent.Evals
dotnet run --project src/EngineeringKnowledgeAgent.Evals                     # everything, from the repository root
dotnet run --project src/EngineeringKnowledgeAgent.Evals -- --retrieval-only # search metrics only, no chat model
```

`--case <id>` (repeatable) runs single cases, `--top <k>` sets k, `--out <folder>` moves the reports
(`eval-results/report.json` and `report.md` by default). Approved change requests are answered by the runner itself,
so a run does not change the PLM data.

The judge has its own settings, `Evals:Judge`, with the same fields as `Agent:Chat`. By default it is the same local
model as the agent, which means the model grades its own answers; set a stronger one for numbers to rely on.

### Quality gate in CI

`--gate <file>` holds a run against thresholds and exits with code 3 when one is missed; the report ends with a table
of the checks. CI uses two gates, described in [`evals/README.md`](evals/README.md#quality-gates):

| Run | When | Cost | Gate |
|---|---|---|---|
| Retrieval, in [`ci.yml`](.github/workflows/ci.yml) after build and tests | every PR and `main` | free, no secrets | `evals/gate-retrieval.json` |
| Agent and judge with Claude, in [`evals.yml`](.github/workflows/evals.yml) | by hand, or the `run-evals` label on a PR | about $1 | `evals/gate-agent.json` |

Both publish the report as the job summary and as an artifact. The retrieval job takes 11–16 minutes, mostly ingesting
the corpus. It is not a required check on `main`, so a PR can merge before it finishes. The second needs the repository
secret `ANTHROPIC_API_KEY`; the secret is not set yet, and this workflow has not run.

## Repository layout

```
src/
  EngineeringKnowledgeAgent.PlmApi   ASP.NET Core mock PLM API (OData, SQL Server)
  EngineeringKnowledgeAgent.Rag      ingestion, chunking, embeddings, retrieval
  EngineeringKnowledgeAgent.Ingestion  CLI that ingests a folder of documents
  EngineeringKnowledgeAgent.Agent    Microsoft Agent Framework agent and tools
  EngineeringKnowledgeAgent.Chat     console chat with the agent
  EngineeringKnowledgeAgent.Api      chat API with server-sent events
  EngineeringKnowledgeAgent.Telemetry  OpenTelemetry setup shared by the services
  EngineeringKnowledgeAgent.Evals    eval runner and quality gates
ui/                                  React/TypeScript chat (Vite)
tests/
  EngineeringKnowledgeAgent.*.Tests  xUnit v3 on Microsoft Testing Platform
evals/                               golden dataset: reference questions with expected sources and tool calls
corpus/
  public/                            public-domain DOE handbooks (PDF)
  synthetic/                         synthetic product documents (Markdown, linked to part numbers)
observability/                       configuration of the local Grafana stack
docs/
  adr/                               architecture decision records
  evaluation.md                      eval results and failure analysis
  data-sources.md                    origin and licence of every document
.github/workflows/                   CI, evals and automated PR review
```

## Data

Only public or synthetic documents and data are used in this repository; [docs/data-sources.md](docs/data-sources.md) lists the origin and licence of each one.

The RAG corpus has two parts that complement each other:

- **5 US DOE Fundamentals Handbooks** (public domain, about 690 pages): how pumps, valves, motors, circuit breakers and instruments work in general.
- **13 synthetic product documents** for the catalog: manuals, datasheets, procedures, specifications, a FAT report and a failure analysis. Their front matter lists the part numbers they apply to, so the agent can join documents with PLM data (for example from a change request to the procedures for its affected parts).

## License

[MIT](LICENSE)
