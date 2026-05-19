// ClientTools — paper Chapter 10 §10.2 and §10.4.
// Each method becomes an MCP tool exposed by the server. Tool names are
// dot-namespaced (server.area.verb) so a host can globally disambiguate.
//
// Authorization pattern:
//   • [Authorize(Policy = ...)] is enforced before the method runs.
//   • The policy-sidecar `AllowsAsync` is consulted for additional context.
//   • Output is classified before being returned (data-loss prevention).
//
// Observability:
//   • An Activity is started for every call with GenAI semconv attributes.
//   • An audit entry is written on every outcome.

using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using McpNorthwind.Mcp.Crm.Auth;
using McpNorthwind.Mcp.Crm.Models;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace McpNorthwind.Mcp.Crm.Tools;

[McpServerToolType]
public sealed class ClientTools(
    ICrmRepository repo,
    IPolicySidecarClient policy,
    IAuditSink audit,
    IHttpContextAccessor http)
{
    private static readonly ActivitySource Activity = new("NorthwindBank.Mcp");

    [Authorize(Policy = AuthPolicies.ReadClient)]
    [McpServerTool(Name = "nb.crm.client.get", Title = "Get client summary")]
    [System.ComponentModel.Description(
        "Returns the canonical summary record for a NorthwindBank client. " +
        "Use this BEFORE any portfolio or note operations to confirm the client exists.")]
    public async Task<ClientSummary?> GetClient(
        [System.ComponentModel.Description("NorthwindBank client identifier, format NB-NNNN.")] string clientId,
        CancellationToken ct)
    {
        using var activity = StartActivity("nb.crm.client.get", new { clientId });
        var actor = ActorOrAnonymous();

        if (!await policy.AllowsAsync("nb.crm.client.get", Args(("clientId", clientId)), actor, ct))
        {
            await audit.WriteAsync(NewAuditEntry("nb.crm.client.get", Args(("clientId", clientId)), "denied_by_policy"), ct);
            throw new UnauthorizedAccessException("Tool call denied by policy.");
        }

        var result = await repo.GetClientAsync(clientId, ct);
        await audit.WriteAsync(NewAuditEntry("nb.crm.client.get", Args(("clientId", clientId)), result is null ? "not_found" : "ok"), ct);
        return result;
    }

    [Authorize(Policy = AuthPolicies.PortfolioRead)]
    [McpServerTool(Name = "nb.crm.portfolio.list", Title = "List portfolios for client")]
    [System.ComponentModel.Description("Lists all NorthwindBank portfolios under a given client. Read-only.")]
    public async Task<IReadOnlyList<Portfolio>> ListPortfolios(
        [System.ComponentModel.Description("NorthwindBank client identifier.")] string clientId,
        CancellationToken ct)
    {
        using var activity = StartActivity("nb.crm.portfolio.list", new { clientId });
        var actor = ActorOrAnonymous();

        if (!await policy.AllowsAsync("nb.crm.portfolio.list", Args(("clientId", clientId)), actor, ct))
        {
            await audit.WriteAsync(NewAuditEntry("nb.crm.portfolio.list", Args(("clientId", clientId)), "denied_by_policy"), ct);
            throw new UnauthorizedAccessException("Tool call denied by policy.");
        }

        var result = await repo.ListPortfoliosAsync(clientId, ct);
        var classification = await policy.ClassifyOutputAsync("nb.crm.portfolio.list", JsonSerializer.Serialize(result), ct);
        if (classification == "restricted")
        {
            await audit.WriteAsync(NewAuditEntry("nb.crm.portfolio.list", Args(("clientId", clientId)), "redacted"), ct);
            throw new InvalidOperationException("Output classified as restricted; redacted.");
        }

        await audit.WriteAsync(NewAuditEntry("nb.crm.portfolio.list", Args(("clientId", clientId)), "ok"), ct);
        return result;
    }

    [Authorize(Policy = AuthPolicies.WriteClient)]
    [McpServerTool(Name = "nb.crm.client.add_note", Title = "Add note to client record")]
    [System.ComponentModel.Description(
        "Appends a relationship-manager note to a client record. " +
        "Requires transactional consent — the host must obtain elicitation/consent " +
        "for this exact operation before invoking.")]
    public async Task<string> AddClientNote(
        [System.ComponentModel.Description("NorthwindBank client identifier.")] string clientId,
        [System.ComponentModel.Description("Body of the note. Plain text, max 4000 chars.")] string body,
        [System.ComponentModel.Description("Optional category tag, e.g. 'kyc' or 'product-pitch'.")] string? category,
        CancellationToken ct)
    {
        using var activity = StartActivity("nb.crm.client.add_note", new { clientId, length = body?.Length ?? 0 });
        var actor = ActorOrAnonymous();
        var employee = http.HttpContext?.User.FindFirstValue("oid") ?? "unknown";

        if (!await policy.AllowsAsync("nb.crm.client.add_note", Args(("clientId", clientId)), actor, ct))
        {
            await audit.WriteAsync(NewAuditEntry("nb.crm.client.add_note", Args(("clientId", clientId)), "denied_by_policy"), ct);
            throw new UnauthorizedAccessException("Tool call denied by policy.");
        }

        var id = await repo.AddNoteAsync(new CreateClientNote(clientId, employee, body ?? string.Empty, category), ct);
        await audit.WriteAsync(NewAuditEntry("nb.crm.client.add_note", Args(("clientId", clientId), ("noteId", id)), "ok"), ct);
        return id;
    }

    // ---- helpers -----------------------------------------------------------

    private Activity? StartActivity(string toolName, object args)
    {
        var a = Activity.StartActivity($"mcp.tool.invoke {toolName}", ActivityKind.Server);
        a?.SetTag("gen_ai.operation.name", "execute_tool");
        a?.SetTag("gen_ai.tool.name", toolName);
        a?.SetTag("server.name", "nb.crm");
        return a;
    }

    private string ActorOrAnonymous() =>
        http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? http.HttpContext?.User.FindFirstValue("sub")
        ?? "anonymous";

    private ToolAuditEntry NewAuditEntry(string tool, IDictionary<string, object?> args, string outcome) => new(
        Timestamp: DateTimeOffset.UtcNow,
        Actor: ActorOrAnonymous(),
        AgentId: http.HttpContext?.Request.Headers["X-Agent-Id"].ToString() ?? "unknown",
        Tool: tool,
        ArgumentsHash: Hash(args),
        Scopes: (http.HttpContext?.User.FindFirstValue("scp") ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries),
        SessionId: http.HttpContext?.Request.Headers["X-Session-Id"].ToString() ?? "unknown",
        Outcome: outcome,
        ErrorClass: null);

    private static Dictionary<string, object?> Args(params (string Key, object? Value)[] kvs)
    {
        var d = new Dictionary<string, object?>(kvs.Length);
        foreach (var (k, v) in kvs) d[k] = v;
        return d;
    }

    private static string Hash(IDictionary<string, object?> args)
    {
        var payload = JsonSerializer.Serialize(args);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes)[..16];
    }
}
