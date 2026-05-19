// Host — paper Chapter 11.
//
// Demonstrates the canonical pattern for consuming MCP servers from a .NET host:
//   1. Discover servers from configuration (in production: from the catalogue).
//   2. Connect over Streamable HTTP with the user's bearer token.
//   3. Adapt MCP tools into IChatClient function tools via Microsoft.Extensions.AI.
//   4. Hand the function tools to Semantic Kernel for planning + execution.

using McpNorthwind.ServiceDefaults;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSingleton(sp =>
{
    var kb = Kernel.CreateBuilder();
    // Replace with your Azure OpenAI endpoint + deployment via configuration.
    kb.AddAzureOpenAIChatCompletion(
        deploymentName: builder.Configuration["AzureOpenAI:Deployment"] ?? "gpt-4o",
        endpoint:       builder.Configuration["AzureOpenAI:Endpoint"]   ?? "https://example.openai.azure.com/",
        apiKey:         builder.Configuration["AzureOpenAI:ApiKey"]     ?? "set-me");
    return kb.Build();
});

var app = builder.Build();
app.MapDefaultEndpoints();

app.MapGet("/", () => "RM Copilot reference host — see /ask?question=...");

app.MapGet("/ask", async (string question, Kernel kernel, IConfiguration config, CancellationToken ct) =>
{
    var crmUrl = config["Mcp:Servers:nb_crm:Url"] ?? "http://localhost:5081/mcp";

    var transport = new SseClientTransport(new SseClientTransportOptions
    {
        Endpoint = new Uri(crmUrl),
        Name = "nb.crm"
    });

    await using var client = await McpClientFactory.CreateAsync(transport, cancellationToken: ct);
    var tools = await client.ListToolsAsync(cancellationToken: ct);

    var chat = kernel.GetRequiredService<IChatCompletionService>().AsChatClient();
    var settings = new Microsoft.SemanticKernel.Connectors.AzureOpenAI.AzureOpenAIPromptExecutionSettings
    {
        FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
    };

    var prompt = $"You are NorthwindBank's RM Copilot. Use the CRM tools to answer:\n\n{question}";
    var response = await chat.GetResponseAsync(prompt, new ChatOptions
    {
        Tools = [.. tools.Cast<AITool>()]
    }, cancellationToken: ct);

    return Results.Ok(new
    {
        question,
        answer = response.Message?.Text,
        toolCalls = response.Message?.Contents.OfType<FunctionCallContent>().Select(c => c.Name).ToArray()
    });
});

app.Run();
