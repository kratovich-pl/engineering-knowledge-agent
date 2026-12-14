using System.Text;
using EngineeringKnowledgeAgent.Agent;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Rag;
using EngineeringKnowledgeAgent.Telemetry;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

// Console chat with the agent. Usage: [question]...  (several questions form one conversation)
Console.OutputEncoding = Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = AppContext.BaseDirectory });
builder.Configuration.AddUserSecrets<Program>().AddEnvironmentVariables();

var connectionString = builder.Configuration.GetConnectionString("Rag");
if (string.IsNullOrEmpty(connectionString))
{
    await Console.Error.WriteLineAsync("Connection string 'Rag' is missing (user secrets or ConnectionStrings__Rag).");
    return 1;
}

builder.AddTelemetry("eka-chat");
builder.Services.AddRag(builder.Configuration, connectionString);
builder.Services.AddEngineeringAgent(builder.Configuration);

using var host = builder.Build();

// The host is never started, so the providers are created here; disposing the host flushes them.
_ = host.Services.GetService<TracerProvider>();
_ = host.Services.GetService<MeterProvider>();
var agent = host.Services.GetRequiredService<AIAgent>();
var session = await agent.CreateSessionAsync();

if (args.Length > 0)
{
    foreach (var question in args)
    {
        Console.WriteLine($"> {question}");
        await AskAsync(question);
    }

    return 0;
}

Console.WriteLine("Ask about documents and parts. /new starts a new conversation, /exit quits.");
while (true)
{
    Console.Write("> ");
    var input = Console.ReadLine()?.Trim();
    if (input is null or "/exit")
    {
        return 0;
    }

    if (input == "/new")
    {
        session = await agent.CreateSessionAsync();
    }
    else if (input.Length > 0)
    {
        await AskAsync(input);
    }
}

async Task AskAsync(string question)
{
    try
    {
        var message = new ChatMessage(ChatRole.User, question);
        var refusedRounds = 0;
        while (message is not null)
        {
            var batch = await RunAsync(message);
            if (batch.Requests.Count == 0)
            {
                break;
            }

            refusedRounds = batch.Problems.Count > 0 && !batch.ForUser.Any() ? refusedRounds + 1 : 0;
            if (refusedRounds > ToolApproval.MaxRefusedRounds)
            {
                // The open requests cannot stay in the history of a conversation that goes on.
                session = await agent.CreateSessionAsync();
                Console.WriteLine("The assistant could not prepare a valid change request. A new conversation was started.");
                break;
            }

            message = await ToolApproval.RespondAsync(batch, AskApprovalAsync);
        }
    }
    catch (HttpRequestException e)
    {
        await Console.Error.WriteLineAsync($"A service is not reachable: {e.Message}");
    }
}

// Streams one run. Returns the approval requests it ended with, to be answered in the next run.
async Task<ApprovalBatch> RunAsync(ChatMessage message)
{
    var midLine = false;
    List<ToolApprovalRequestContent> requests = [];
    await foreach (var update in agent.RunStreamingAsync(message, session))
    {
        requests.AddRange(update.Contents.OfType<ToolApprovalRequestContent>());
        // A write call is shown by the approval prompt; it reappears here even when rejected.
        foreach (var call in update.Contents.OfType<FunctionCallContent>().Where(c => c.Name != AgentTools.CreateChangeRequest))
        {
            var arguments = string.Join(", ", call.Arguments?.Select(a => $"{a.Key}: {a.Value}") ?? []);
            Console.WriteLine($"{(midLine ? Environment.NewLine : null)}  [{call.Name}({arguments})]");
            midLine = false;
        }

        if (update.Text.Length > 0)
        {
            Console.Write(update.Text);
            midLine = !update.Text.EndsWith('\n');
        }
    }

    Console.WriteLine();
    return await ToolApproval.ReviewAsync(requests, host.Services.GetRequiredService<AgentTools>().FindProblemAsync);
}

ValueTask<bool> AskApprovalAsync(FunctionCallContent call, CancellationToken cancellationToken)
{
    Console.WriteLine($"The assistant wants to run {ToolApproval.Describe(call)}");
    Console.WriteLine($"Requested by: {host.Services.GetRequiredService<ChangeRequestAuthor>().Name}");

    // Only a person at the keyboard can approve: piped input is never an approval.
    if (Console.IsInputRedirected)
    {
        Console.WriteLine("Rejected: approval needs an interactive console.");
        return ValueTask.FromResult(false);
    }

    Console.Write("Approve? [y/N] ");
    var approved = Console.ReadLine()?.Trim().ToUpperInvariant() is "Y" or "YES";
    Console.WriteLine(approved ? "Approved." : "Rejected.");
    return ValueTask.FromResult(approved);
}
