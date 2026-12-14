using System.Text;
using System.Text.Json;
using EngineeringKnowledgeAgent.Agent;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Agent.Chat;
using EngineeringKnowledgeAgent.Agent.Observability;
using EngineeringKnowledgeAgent.Agent.Plm;
using EngineeringKnowledgeAgent.Evals.Dataset;
using EngineeringKnowledgeAgent.Evals.Judging;
using EngineeringKnowledgeAgent.Evals.Reporting;
using EngineeringKnowledgeAgent.Evals.Running;
using EngineeringKnowledgeAgent.Rag;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Search;
using Microsoft.Agents.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Eval runner. Usage: [--retrieval-only] [--case <id>]... [--top <k>] [--dataset <file>] [--out <folder>]
//        [--gate <file>]
// Exit code: 0 the run is complete, 1 some cases ended in an error, 2 it could not run,
// 3 it missed a threshold of the --gate file. With a gate, its maxErrors decides about errors instead of code 1.
Console.OutputEncoding = Encoding.UTF8;

var retrievalOnly = false;
var only = new HashSet<string>(StringComparer.Ordinal);
var top = DocumentSearch.DefaultTop;
var datasetPath = Path.Combine("evals", "golden.yaml");
var output = "eval-results";
string? gatePath = null;
for (var i = 0; i < args.Length; i++)
{
    var value = i + 1 < args.Length ? args[i + 1] : null;
    switch (args[i])
    {
        case "--retrieval-only":
            retrievalOnly = true;
            continue;
        case "--case" when value is not null:
            only.Add(value);
            break;
        case "--top" when int.TryParse(value, out var k) && k is >= 1 and <= DocumentSearch.MaxTop:
            top = k;
            break;
        case "--dataset" when value is not null:
            datasetPath = value;
            break;
        case "--out" when value is not null:
            output = value;
            break;
        case "--gate" when value is not null:
            gatePath = value;
            break;
        default:
            await Console.Error.WriteLineAsync($"Unknown or incomplete argument '{args[i]}'.");
            return 2;
    }

    i++;
}

if (!File.Exists(datasetPath))
{
    await Console.Error.WriteLineAsync($"No dataset at '{datasetPath}'. Run from the repository root or pass --dataset.");
    return 2;
}

// Read before the run, so that a mistake in the file does not cost a whole run.
QualityGate? gate = null;
if (gatePath is not null)
{
    try
    {
        gate = QualityGate.Parse(await File.ReadAllTextAsync(gatePath));
    }
    catch (Exception e) when (e is IOException or JsonException)
    {
        await Console.Error.WriteLineAsync($"Cannot use the gate '{gatePath}': {e.Message}");
        return 2;
    }
}

var dataset = GoldenDataset.Parse(await File.ReadAllTextAsync(datasetPath));
var cases = dataset.Cases.Where(c => only.Count == 0 || only.Contains(c.Id)).ToList();
if (retrievalOnly)
{
    cases = cases.Where(c => c.Sources.Count > 0).ToList();
}

if (cases.Count == 0 || only.Except(dataset.Cases.Select(c => c.Id)).Any())
{
    await Console.Error.WriteLineAsync("No case to run, or an unknown --case id.");
    return 2;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = AppContext.BaseDirectory });
builder.Configuration.AddUserSecrets<Program>().AddEnvironmentVariables();

var connectionString = builder.Configuration.GetConnectionString("Rag");
if (string.IsNullOrEmpty(connectionString))
{
    await Console.Error.WriteLineAsync("Connection string 'Rag' is missing (user secrets or ConnectionStrings__Rag).");
    return 2;
}

builder.Services.AddRag(builder.Configuration, connectionString);
builder.Services.AddEngineeringAgent(builder.Configuration);
builder.Services.AddHttpClient<PlmClient>().AddHttpMessageHandler(() => new DryRunPlmHandler());
using var host = builder.Build();

var chat = host.Services.GetRequiredService<ChatSettings>();
var judgeSettings = builder.Configuration.GetSection("Evals:Judge").Get<ChatSettings>() ?? new ChatSettings();
var embeddingModel = host.Services.GetRequiredService<EmbeddingService>().Model;

async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, CancellationToken cancellationToken)
{
    var scope = host.Services.CreateAsyncScope();
    await using (scope.ConfigureAwait(false))
    {
        return await scope.ServiceProvider.GetRequiredService<DocumentSearch>()
            .SearchAsync(query, top: top, cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

// Fail at once when a service is down, instead of once per case.
try
{
    if ((await SearchAsync("pump", stop.Token)).Count == 0)
    {
        await Console.Error.WriteLineAsync("The document store is empty. Ingest the corpus first.");
        return 2;
    }

    if (!retrievalOnly)
    {
        var scope = host.Services.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            await scope.ServiceProvider.GetRequiredService<PlmClient>().GetRevisionsAsync("ASM-10001", stop.Token);
        }
    }
}
catch (Exception e) when (!stop.IsCancellationRequested)
{
    await Console.Error.WriteLineAsync($"A service is not ready: {e.Message}");
    return 2;
}

using var judgeClient = retrievalOnly ? null : ChatClientFactory.Create(judgeSettings);
Judge? judge = null;
if (judgeClient is not null)
{
    var options = ChatClientFactory.CreateOptions(judgeSettings);
    judge = new Judge(judgeClient, options);
}

var runner = new EvalRunner(SearchAsync, retrievalOnly ? null : host.Services.GetRequiredService<AIAgent>(), judge,
    retrievalOnly ? null : host.Services.GetRequiredService<AgentTools>());
var settings = new RunSettings(
    DateTimeOffset.UtcNow,
    dataset.Version,
    top,
    embeddingModel,
    retrievalOnly ? null : chat.Model,
    retrievalOnly ? null : judgeSettings.Model);

var results = new List<CaseResult>();
foreach (var golden in cases)
{
    var result = await runner.RunAsync(golden, stop.Token);
    results.Add(result);
    Console.WriteLine($"[{results.Count}/{cases.Count}] {golden.Id}{(result.Error is null ? null : $"  ERROR {result.Error}")}");
}

var report = EvalReport.Create(
    settings,
    results,
    builder.Configuration.GetSection($"Agent:Pricing:{chat.Model}").Get<ModelPrice>(),
    builder.Configuration.GetSection($"Agent:Pricing:{judgeSettings.Model}").Get<ModelPrice>());

var checks = gate?.Check(report.Summary);
var markdown = checks is null
    ? report.ToMarkdown()
    : report.ToMarkdown() + Environment.NewLine + QualityGate.ToMarkdown(checks);

Directory.CreateDirectory(output);
await File.WriteAllTextAsync(Path.Combine(output, "report.json"), report.ToJson());
await File.WriteAllTextAsync(Path.Combine(output, "report.md"), markdown);
Console.WriteLine();
Console.WriteLine(markdown);
Console.WriteLine($"Reports written to {Path.GetFullPath(output)}");
if (checks is not null)
{
    return checks.All(c => c.Passed) ? 0 : 3;
}

return report.Summary.Errors == 0 ? 0 : 1;
