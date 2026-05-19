// Policy sidecar client — paper Chapter 9.
// The sidecar makes a binary deny/allow decision (`/evaluate`) on outbound
// tool calls and classifies tool output (`/classify-output`) for
// data-exfiltration markers before it is returned to the host.

namespace McpNorthwind.Mcp.Crm.Tools;

public interface IPolicySidecarClient
{
    Task<bool> AllowsAsync(string toolName, IDictionary<string, object?> arguments, string actor, CancellationToken ct);
    Task<string> ClassifyOutputAsync(string toolName, string output, CancellationToken ct);
}

internal sealed class PolicySidecarClient(HttpClient http, ILogger<PolicySidecarClient> log) : IPolicySidecarClient
{
    public async Task<bool> AllowsAsync(string toolName, IDictionary<string, object?> arguments, string actor, CancellationToken ct)
    {
        try
        {
            var resp = await http.PostAsJsonAsync("/evaluate", new { tool = toolName, arguments, actor }, ct);
            if (!resp.IsSuccessStatusCode)
            {
                log.LogWarning("Policy sidecar returned {status}; failing closed", resp.StatusCode);
                return false;
            }
            var body = await resp.Content.ReadFromJsonAsync<PolicyDecision>(cancellationToken: ct);
            return body?.Allow == true;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Policy sidecar unavailable; failing closed");
            return false;
        }
    }

    public async Task<string> ClassifyOutputAsync(string toolName, string output, CancellationToken ct)
    {
        try
        {
            var resp = await http.PostAsJsonAsync("/classify-output", new { tool = toolName, output }, ct);
            if (!resp.IsSuccessStatusCode) return "unknown";
            var body = await resp.Content.ReadFromJsonAsync<ClassificationResult>(cancellationToken: ct);
            return body?.Classification ?? "unknown";
        }
        catch
        {
            return "unknown";
        }
    }

    private sealed record PolicyDecision(bool Allow, string? Reason);
    private sealed record ClassificationResult(string Classification, double Confidence);
}
