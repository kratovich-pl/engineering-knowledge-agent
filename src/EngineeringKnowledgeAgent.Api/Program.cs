using EngineeringKnowledgeAgent.Agent;
using EngineeringKnowledgeAgent.Api.Conversations;
using EngineeringKnowledgeAgent.Rag;

var builder = WebApplication.CreateBuilder(args);

// Connection string "Rag" comes from user secrets / environment (ConnectionStrings__Rag).
var connectionString = builder.Configuration.GetConnectionString("Rag");
if (string.IsNullOrEmpty(connectionString))
{
    throw new InvalidOperationException("Connection string 'Rag' is missing (user secrets or ConnectionStrings__Rag).");
}

builder.Services.AddRag(builder.Configuration, connectionString);
builder.Services.AddEngineeringAgent(builder.Configuration);
builder.Services.AddSingleton<ConversationStore>();
builder.Services.AddSingleton<ChatRunner>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapConversations();

await app.RunAsync();
