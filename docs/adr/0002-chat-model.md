# ADR 0002: Chat model

- **Status:** Accepted
- **Date:** 2026-12-11
- **Issue:** #9

## Context

The agent needs a model that calls tools reliably. [ADR 0001](0001-vector-store-and-embedding-model.md) assumed Claude. The project should also run without any account, and the development machine has an NVIDIA RTX 3060 with 12 GB of memory.

## Decision

Default to **`qwen3.5:9b` through Ollama**; **Claude** is selected by configuration alone. The agent only sees `IChatClient`; the provider-specific code is one factory (`ChatClientFactory`).

| Setting (`Agent:Chat:*`) | Local (default) | Claude |
|---|---|---|
| `Provider` | `Ollama` | `Anthropic` |
| `Model` | `qwen3.5:9b` | for example `claude-opus-5-5` |
| `ApiKey` | not needed | user secrets, or `ANTHROPIC_API_KEY` |

## Why

- **No keys and no cost** to run the project, and product data stays on the machine.
- **It fits the GPU:** with a 16k context the chat model takes about 6 GB and the embedding model about 1 GB, both fully on the GPU. Models of 27B and more do not fit.
- Ollama settings that matter: the context window is set explicitly (`ContextLength`, 16384), because a small default silently drops the oldest messages; thinking is off to keep answers fast.

## Trade-offs

- A 9B model chooses tools and answers completely less reliably than Claude. The [evals](../evaluation.md) measured 78.7 % correct answers for `qwen3.5:9b` against 100 % for `claude-sonnet-5-5` (2026-12-12).
- A long conversation can still exceed the local context window. There is no history trimming yet.
- The Claude path is covered by tests of the configuration; against the real API it has been exercised by one eval run with `claude-sonnet-5-5` (2026-12-12).
- Server-side refusal fallbacks of the Claude API are not enabled.
