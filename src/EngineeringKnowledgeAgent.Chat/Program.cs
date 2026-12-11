using System.Text;
using EngineeringKnowledgeAgent.Agent;
using EngineeringKnowledgeAgent.Rag;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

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

builder.Services.AddRag(builder.Configuration, connectionString);
builder.Services.AddEngineeringAgent(builder.Configuration);

using var host = builder.Build();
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
        var midLine = false;
        await foreach (var update in agent.RunStreamingAsync(question, session))
        {
            foreach (var call in update.Contents.OfType<FunctionCallContent>())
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
    }
    catch (HttpRequestException e)
    {
        await Console.Error.WriteLineAsync($"A service is not reachable: {e.Message}");
    }
}
