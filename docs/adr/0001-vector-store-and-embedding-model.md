# ADR 0001: Vector store and embedding model

- **Status:** Accepted
- **Date:** 2026-12-06
- **Issue:** #6

## Context

The RAG pipeline (#7, #8) needs a place to store chunk embeddings and a model to compute them. The constraints:

- **Corpus size:** 18 documents, about 225 000 tokens (see [data sources](../data-sources.md)). At about 500 tokens per chunk that is roughly 500–600 chunks, and it will stay below a few thousand even if the corpus triples.
- **Stack:** .NET 10, EF Core 10, SQL Server 2025 already runs in Docker Compose for the PLM API. The agent is built on Microsoft Agent Framework, whose abstractions come from Microsoft.Extensions.AI (`IChatClient`, `IEmbeddingGenerator`).
- **Public showcase:** anyone who clones the repository should be able to run the pipeline and the evals. Every key or account they need is a reason not to.
- **CI quality gate (#16):** the evals run on every PR, so ingestion and retrieval must be reproducible and must not need paid calls just to embed text.
- **Domain:** engineering documentation in PLM is often confidential. The ability to keep documents inside the company network is a real requirement, not just a nice-to-have.

## Decision 1: Vector store — SQL Server 2025 `VECTOR`

### Options

| | SQL Server 2025 `VECTOR` | PostgreSQL + pgvector | Qdrant |
|---|---|---|---|
| Extra infrastructure | None: already in Compose | A second database | A second service |
| Exact search | `VECTOR_DISTANCE`, GA | `<=>` operators, GA | Yes |
| Approximate index (ANN) | DiskANN, **preview** in SQL Server 2025 (GA only in Azure SQL) | HNSW / IVFFlat, GA | HNSW, GA, the most mature of the three |
| .NET access | EF Core 10: `SqlVector<float>`, `EF.Functions.VectorDistance` | EF Core via Npgsql + pgvector plugin | Qdrant .NET client / Microsoft.Extensions.VectorData connector |
| Filtering on metadata (part numbers, document type, revision) | Plain SQL `WHERE` and joins, including joins to PLM tables | Plain SQL | Payload filters |
| Hybrid search (keywords + vectors) | Full-text search in the same database | `tsvector` in the same database | Sparse vectors |
| Backups, security, operations | Same as the PLM database | Separate | Separate |

### Decision

Store chunks and their embeddings in **SQL Server 2025**, in the same instance as the PLM data but in their own schema (`rag`), with a `VECTOR(1024)` column. Search with **exact** `VECTOR_DISTANCE` (cosine) through EF Core 10.

### Why

- **Exact search is enough at this scale.** A full scan over a few thousand 1024-dimension vectors is fast, so the preview ANN index is not needed. Exact search also has 100 % recall, which makes retrieval eval results depend only on chunking and embeddings, not on index tuning.
- **One database instead of two.** No second service in Compose, CI or a later Azure deployment.
- **Metadata filters and joins stay in SQL.** A question like "procedures for the parts affected by CR-000007" can filter chunks by part number with an ordinary join, without copying PLM data into a vector store payload.
- **It matches the target environment.** Aras Innovator runs on SQL Server, and showing vector search inside the database the PLM already uses is the more relevant story.

### Trade-offs

- DiskANN is preview in SQL Server 2025 and needs `PREVIEW_FEATURES = ON`. If the corpus grows to hundreds of thousands of chunks, enable the vector index (or move to Azure SQL, where it is GA). EF Core 10 cannot express `VECTOR_SEARCH` yet (EF Core 11 adds it), so ANN queries would need raw SQL until then.
- Qdrant offers more vector-specific features (quantisation, named vectors, sparse plus dense). None of them is needed for this corpus.
- Retrieval code goes through a small `IChunkStore` interface, so another store could be added later without touching the agent.

## Decision 2: Embedding model — local, via Ollama

### Options

| | Local: Ollama (`qwen3-embedding:0.6b`, `embeddinggemma`) | Voyage AI (`voyage-4`) | OpenAI / Azure OpenAI (`text-embedding-3-small`) |
|---|---|---|---|
| Price per 1M tokens | Free (own CPU/GPU) | $0.06 (200M free tokens) | $0.02 |
| Cost to embed the whole corpus once | $0 | ~$0.014 (or free tier) | ~$0.005 |
| Keys / accounts for someone cloning the repo | None | Voyage account and key | OpenAI key or Azure subscription |
| CI | Ollama service container, model cached | Secret in GitHub Actions | Secret in GitHub Actions |
| Documents leave the machine | No | Yes | Yes |
| .NET integration | `IEmbeddingGenerator` via OllamaSharp | No official .NET SDK; small HTTP client needed | Official SDK, `IEmbeddingGenerator` |
| Retrieval quality | Good, below the best hosted models | Best of the three; Anthropic's recommended embedding provider for Claude-based RAG | Good |
| Reproducibility | Model pinned by tag and digest; same vectors on every run | Provider can update a model behind the same name | Same |

Embedding cost does not decide anything at this corpus size: re-embedding everything costs less than a cent with any hosted option.

### Decision

Default to **`qwen3-embedding:0.6b` through Ollama**, 1024 dimensions, behind `IEmbeddingGenerator<string, Embedding<float>>` from Microsoft.Extensions.AI. Provider, model name, dimensions and endpoint come from configuration (`Rag:Embeddings:*`), as `CLAUDE.md` requires.

### Why

- **No keys needed to run the project.** Cloning the repository, `docker compose up` and running ingestion and the retrieval evals works without any account. That matters most for a public showcase.
- **Reproducible CI.** A pinned local model gives identical vectors on every run, so changes in retrieval metrics come from code changes, not from a provider updating its model.
- **Documents stay local.** That is the realistic requirement for confidential engineering data and a deliberate point in the design story.
- **`qwen3-embedding:0.6b` over `embeddinggemma`:** both are small enough for a CPU and both score well on MTEB retrieval. Qwen3 has an Apache 2.0 licence (Gemma models have their own terms of use with use restrictions), a 32k-token input limit (no truncation risk for long chunks) and supports query instructions. The choice is checked, not assumed: the retrieval eval (#15) will compare both models, plus one hosted model if a key is available, on the golden dataset (#14), and this ADR will be updated if the numbers say otherwise.

### Trade-offs

- **Quality ceiling:** a 0.6B local model is not as good as `voyage-4`. Because everything goes through `IEmbeddingGenerator`, switching is a configuration change plus re-ingestion, and the eval shows whether the gain is worth it.
- **Changing the model means re-ingesting.** Vectors from different models cannot be mixed, and the column dimension is fixed. Each chunk row stores the embedding model name and the ingestion uses the content hash (#7), so a model change re-embeds every chunk and nothing else.
- **CI time:** the first CI run pulls the model (about 0.6 GB); later runs restore it from the cache. Measured in #7: ingesting the whole corpus (18 documents, 622 chunks) takes about half a minute on a developer machine with a native Ollama. The time on a CI runner CPU is not measured yet and is expected to be minutes (#16).
- **Asymmetric prompts:** Qwen3 embeds queries with an instruction prefix and documents without one. The embedding service has to apply that consistently, or retrieval quality drops silently. #7 adds a unit test for it.

## Cost per request

The chat model is chosen in #9 (see [ADR 0002](0002-chat-model.md): a local model by default). The estimates below are for Claude, accessed through `IChatClient`, with the model name from configuration. Estimates for one user question answered by the agent: about 3 model calls in the tool loop, about 18 000 input tokens in total (system prompt, tool definitions, 5 retrieved chunks of about 500 tokens, tool results) and about 1 000 output tokens. Prices are Anthropic API list prices per 1M tokens (input / output) as of 2026-12.

| Model | Price | Cost per question (no caching) |
|---|---|---|
| Claude Opus 5.5 | $4 / $20 | ~$0.09 |
| Claude Sonnet 5.5 | $2 / $10 | ~$0.05 |
| Claude Haiku 5.5 | $0.10 / $0.50 | ~$0.002 |
| Embedding the question (local Ollama) | — | $0 |
| Vector search (SQL Server) | — | $0 (existing instance) |

- Prompt caching of the stable prefix (system prompt and tool definitions) lowers the input cost of the second and third calls in the loop.
- **One eval run** (40 questions plus an LLM judge call each) costs roughly $4–5 with Opus 5.5 or about $2 with Sonnet 5.5. A run on every PR is affordable; the eval workflow (#16) should still run the LLM-graded part only when relevant paths change.
- The model that answers and the model that judges can differ (#15). A cheaper judge is fine as long as its agreement with hand-graded samples is checked.

## Consequences

- #7 (ingestion) creates the `rag` schema with an EF Core migration, the `Chunks` table with `VECTOR(1024)` and the embedding model name, a content hash per document, and uses `IEmbeddingGenerator` through OllamaSharp.
- `docker-compose.yml` gets an `ollama` service. The model is pulled by a one-off init step, not baked into an image.
- `.env.example` documents the `Rag:Embeddings:*` settings. No key is needed for the default setup.
- #8 (search) uses `EF.Functions.VectorDistance` with metadata filters; hybrid keyword search is optional and only added if the retrieval eval shows misses on exact identifiers (part numbers like `PUR-30088` are a likely case).
