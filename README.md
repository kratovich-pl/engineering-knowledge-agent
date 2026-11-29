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
dotnet build
dotnet test
dotnet run --project src/EngineeringKnowledgeAgent.PlmApi   # http://localhost:5232/health
```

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
