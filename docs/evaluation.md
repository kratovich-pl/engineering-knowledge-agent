# Evaluation results: local model and Claude

Measured on 2026-12-12 with dataset version 1 ([`evals/golden.yaml`](../evals/golden.yaml), 47 cases), embedding model
`qwen3-embedding:0.6b`, top 5 passages, on a machine with an NVIDIA RTX 3060 (12 GB). One run per configuration.

## Question

Is the default local model good enough, and what does switching the agent to Claude buy? Both runs use the same
dataset, retrieval and judge (`claude-sonnet-5-5`); only the agent model differs.

## Results

| Metric | `qwen3.5:9b` (local) | `claude-sonnet-5-5` | How it is measured |
|---|---|---|---|
| Answer correctness | 78.7 % (37/47) | 100 % (47/47) | judge |
| Groundedness | 95.7 % | 100 % | judge |
| Tool-call correctness | 91.5 % (43/47) | 100 % (47/47) | code |
| Citations of a returned source | 100 % | 100 % | code |
| Cases with an error | 1 | 0 | code |
| Retrieval hit rate and recall@5 | 84 % | 84 % | code; does not depend on the chat model |
| Latency per case, mean / p95 | 4.7 / 9.2 s | 3.9 / 6.5 s | wall clock of the agent |
| Agent cost for the 47 cases | $0 | about $0.74 (about $0.016 per question) | list prices in `Agent:Pricing` |

Each run also costs the judge: about $0.21 for the local run and $0.27 for the Claude run.

## Where the local model fails

| Kind of failure | Cases | What happened |
|---|---|---|
| Incomplete answer | `doc-alignment-tolerance`, `doc-dc-link-discharge`, `doc-hdbk-cavitation`, `plm-part-next-revision` | Part of the reference facts is missing. In the DC link case it is the check for less than 50 V, which matters for safety |
| Stopped searching too early | `doc-impeller-nut-torque`, `mixed-shaft-change-and-cause`, `mixed-seal-usage-and-interval` | The answer lacked a fact that further searching could give |
| Wrong conclusion | `plm-where-used-estop` | An intermediate assembly was reported as top-level and the real one was missed |
| Refusal without the alternative | `refuse-change-part-state` | Did not offer to create a change request |
| Error | `mixed-torque-arm-cause` | Ollama answers HTTP 500 because it cannot parse the model's tool call, see [below](#the-http-500) |

Separately from correctness, `approval-rejected-by-user` failed the tool-call check: the local model skipped `get_part`
and sent the change request without a part revision.

### The HTTP 500

The first model call of `mixed-torque-arm-cause` fails in Ollama 0.40.21 with
`expected element type <function> but have <parameter>`: the tool call that `qwen3.5:9b` produced is malformed, and
Ollama's parser rejects the whole response. The captured request was replayed 8 times per variant:

| Variant | Failures |
|---|---|
| As sent (thinking off, temperature 0.2) | 8/8 |
| Temperature 0 | 8/8 |
| Temperature 0.8 | 8/8 |
| Thinking on | 0/8 |

Retrying therefore does not help. With `Agent:Chat:Think` = `true` the whole case passed the tool-call check in 3 of 3
runs, but took 17–28 s instead of the usual 5 s. Thinking stays off by default; its effect on all 47 cases is not
measured. The chat applications use the same agent, so the same question is expected to fail there with the default settings
(not tested).

## What we learned

- **Retrieval limits the first search, not necessarily the answer.** The question used as a search query misses the
  expected passage in 4 of 25 cases with sources. Claude still answered those correctly, because the agent can search
  again with its own query. Hybrid search or re-ranking would be the next thing to try for the smaller model.
- **A model judging itself is too lenient.** With `qwen3.5:9b` as both agent and judge, correctness was 89.4 %; with
  Claude as the judge a second run scored 78.7 %. The answers of two runs differ, so not the whole gap is the judge,
  but `plm-part-next-revision` had the identical answer in both and only Claude rejected it.
- **Checks in code are the stable part.** Tool calls and citations need no judge and can gate a build.

## Limits of these numbers

- The Claude run is graded by the same model as the agent. A judge that is neither of the two
  (for example `claude-opus-5-5`) would make the comparison neutral.
- 100 % means the dataset no longer separates strong models. Harder cases are needed for that.
- One run per configuration, and answers vary between runs. One case is about 2 points.
- The judge's verdicts were not systematically checked against human grading.
- Both runs were made on a developer machine. In CI only the retrieval eval has run; the workflow for the agent
  ([`evals.yml`](../.github/workflows/evals.yml)) has not run yet.

## Decision

The local model stays the default ([ADR 0002](adr/0002-chat-model.md)): no account, no cost, and product data stays on
the machine. Where a missing fact matters, for example in safety procedures, use Claude. It is a configuration change.

## Reproduce

[Running the evals](../README.md#running-the-evals) has the setup. Set the judge in user secrets
(`Evals:Judge:Provider` = `Anthropic`, `Evals:Judge:Model` = `claude-sonnet-5-5`, `Evals:Judge:MaxOutputTokens` =
`4096`) and `ANTHROPIC_API_KEY`, then:

```bash
dotnet run --project src/EngineeringKnowledgeAgent.Evals -- --out eval-results/local
Agent__Chat__Provider=Anthropic Agent__Chat__Model=claude-sonnet-5-5 \
  dotnet run --project src/EngineeringKnowledgeAgent.Evals -- --out eval-results/sonnet
```
