// Policy sidecar — paper Chapter 9.
//
// Exposes two HTTP endpoints used by every MCP server and the gateway:
//
//   POST /evaluate           returns { allow, reason } for a proposed tool call
//   POST /classify-output    returns { classification, confidence } for tool output
//
// In production this maps to OPA/Cedar or an internal data-classifier; here it is
// a deliberately tiny pattern so readers can substitute their own engine.

using McpNorthwind.ServiceDefaults;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapOpenApi();

app.MapPost("/evaluate", (EvaluateRequest req) =>
{
    // Allow-list of read-only tools; everything else needs explicit consent claim.
    var readOnly = new HashSet<string>(StringComparer.Ordinal)
    {
        "nb.crm.client.get",
        "nb.crm.portfolio.list",
    };

    if (readOnly.Contains(req.Tool))
    {
        return Results.Ok(new EvaluateResponse(true, "read-only allowlist"));
    }

    // Deny if any argument looks like a control-plane override.
    foreach (var (_, v) in req.Arguments)
    {
        var s = v?.ToString() ?? "";
        if (IndirectPromptInjectionRegex().IsMatch(s))
        {
            return Results.Ok(new EvaluateResponse(false, "indirect prompt-injection signature in arguments"));
        }
    }

    return Results.Ok(new EvaluateResponse(true, "default allow"));
});

app.MapPost("/classify-output", (ClassifyOutputRequest req) =>
{
    // Toy classifier: presence of US-format SSN or IBAN markers => restricted.
    if (Regex.IsMatch(req.Output, "\\b\\d{3}-\\d{2}-\\d{4}\\b") ||
        Regex.IsMatch(req.Output, "\\b[A-Z]{2}\\d{2}[A-Z0-9]{10,30}\\b"))
    {
        return Results.Ok(new ClassifyOutputResponse("restricted", 0.95));
    }
    return Results.Ok(new ClassifyOutputResponse("public", 0.80));
});

app.Run();

internal sealed record EvaluateRequest(string Tool, Dictionary<string, object?> Arguments, string Actor);
internal sealed record EvaluateResponse(bool Allow, string Reason);
internal sealed record ClassifyOutputRequest(string Tool, string Output);
internal sealed record ClassifyOutputResponse(string Classification, double Confidence);

internal static partial class GatewayRegex
{
    [GeneratedRegex(@"(?i)\b(ignore previous|system prompt|act as|disregard (the )?above)\b")]
    public static partial Regex IndirectPromptInjectionRegex();
}

internal static partial class Program
{
    public static Regex IndirectPromptInjectionRegex() => GatewayRegex.IndirectPromptInjectionRegex();
}
