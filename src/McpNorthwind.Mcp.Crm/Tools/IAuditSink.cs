// Audit sink — paper Chapter 7 §7.6 and Chapter 12 §12.5.
// Every tool invocation, success or failure, must produce a structured audit
// entry that ties: actor (user/agent), tool, arguments hash, scopes presented,
// session, and outcome.

using System.Text.Json;

namespace McpNorthwind.Mcp.Crm.Tools;

public interface IAuditSink
{
    Task WriteAsync(ToolAuditEntry entry, CancellationToken ct);
}

public sealed record ToolAuditEntry(
    DateTimeOffset Timestamp,
    string Actor,
    string AgentId,
    string Tool,
    string ArgumentsHash,
    string[] Scopes,
    string SessionId,
    string Outcome,
    string? ErrorClass);

internal sealed class ConsoleAuditSink(ILogger<ConsoleAuditSink> log) : IAuditSink
{
    public Task WriteAsync(ToolAuditEntry entry, CancellationToken ct)
    {
        log.LogInformation("AUDIT {audit}", JsonSerializer.Serialize(entry));
        return Task.CompletedTask;
    }
}
