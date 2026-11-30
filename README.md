# Engineering Knowledge Agent

An AI assistant for manufacturing engineers, built on **.NET 10** and **Microsoft Agent Framework**.
It answers questions over technical documentation (RAG with source citations) and works with product data — parts, BOMs, where-used and change requests — through a PLM-style OData API.

> 🚧 Work in progress. See the [project board](https://github.com/users/kratovich-pl/projects/2) for the current status.

## Features (planned)

- **RAG pipeline** — PDF/Markdown ingestion → chunking → embeddings → vector search with citations
- **Tool-calling agent** (Microsoft Agent Framework) — `search_docs`, `get_part`, `get_bom`, `where_used`, `create_change_request`
- **Mock PLM API** — ASP.NET Core + SQL Server, OData endpoints, synthetic data
- **Human-in-the-loop** — write operations require explicit human approval
- **Evals** — retrieval hit rate, groundedness (LLM-as-judge), tool-call correctness; run in CI as a quality gate
- **Observability** — OpenTelemetry → Grafana: latency, tokens, tool calls
- **Mini UI** — React/TypeScript chat with streaming and source links
- **Deployment** — Docker Compose, GitHub Actions; optional Azure Container Apps via Terraform

## Architecture

_TBD — diagram._

## Eval results

_TBD._

## Design decisions & trade-offs

_TBD — chunking strategy, agent vs. fixed pipeline, guardrails, cost per request, when fine-tuning would be justified._

## Getting started

**Prerequisites:** .NET 10 SDK, Docker Desktop.

```bash
cp .env.example .env          # set MSSQL_SA_PASSWORD
docker compose up -d --wait   # SQL Server 2025
dotnet tool restore           # dotnet-ef
dotnet build
dotnet test                   # schema tests start their own SQL Server container (Testcontainers)

# Connection string for the PLM API (kept in user secrets, not in the repo)
dotnet user-secrets set ConnectionStrings:Plm "Server=localhost,1433;Database=Plm;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True" --project src/EngineeringKnowledgeAgent.PlmApi
dotnet ef database update --project src/EngineeringKnowledgeAgent.PlmApi   # also seeds an empty database

dotnet run --project src/EngineeringKnowledgeAgent.PlmApi   # http://localhost:5232/health
```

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

About 200 parts, 150 BOM lines. Part numbers: `ASM-1xxxx` assemblies, `MFG-2xxxx` manufactured, `PUR-3xxxx` purchased.

## Repository layout

```
src/
  EngineeringKnowledgeAgent.PlmApi   ASP.NET Core mock PLM API (OData, SQL Server)
  EngineeringKnowledgeAgent.Rag      ingestion, chunking, embeddings, retrieval
  EngineeringKnowledgeAgent.Agent    Microsoft Agent Framework agent and tools
  EngineeringKnowledgeAgent.Evals    eval runner (CI quality gate)
tests/
  EngineeringKnowledgeAgent.*.Tests  xUnit v3 on Microsoft Testing Platform
```

## Data

Only public or synthetic documents and data are used in this repository.

## License

[MIT](LICENSE)
