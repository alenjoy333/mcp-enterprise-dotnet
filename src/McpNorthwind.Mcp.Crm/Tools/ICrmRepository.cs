using McpNorthwind.Mcp.Crm.Models;

namespace McpNorthwind.Mcp.Crm.Tools;

public interface ICrmRepository
{
    Task<ClientSummary?> GetClientAsync(string clientId, CancellationToken ct);
    Task<IReadOnlyList<Portfolio>> ListPortfoliosAsync(string clientId, CancellationToken ct);
    Task<string> AddNoteAsync(CreateClientNote note, CancellationToken ct);
}

internal sealed class FakeCrmRepository : ICrmRepository
{
    private readonly Dictionary<string, ClientSummary> _clients = new()
    {
        ["NB-0001"] = new("NB-0001", "Northwind Holdings AG",  "PRIVATE",   "EMP-204", "Active", new(2019, 4, 1)),
        ["NB-0002"] = new("NB-0002", "Aurora Manufacturing SE", "CORPORATE", "EMP-204", "Active", new(2021, 9, 12)),
        ["NB-0003"] = new("NB-0003", "Lindgren Family Trust",   "PRIVATE",   "EMP-117", "Watch",  new(2017, 1, 30)),
    };

    public Task<ClientSummary?> GetClientAsync(string clientId, CancellationToken ct) =>
        Task.FromResult(_clients.TryGetValue(clientId, out var c) ? c : null);

    public Task<IReadOnlyList<Portfolio>> ListPortfoliosAsync(string clientId, CancellationToken ct)
    {
        IReadOnlyList<Portfolio> result = clientId switch
        {
            "NB-0001" => [new("PF-001", "NB-0001", 12_500_000m, 6.4m, "EUR", DateOnly.FromDateTime(DateTime.UtcNow))],
            "NB-0002" => [new("PF-014", "NB-0002",  4_800_000m, 2.1m, "EUR", DateOnly.FromDateTime(DateTime.UtcNow))],
            _ => Array.Empty<Portfolio>()
        };
        return Task.FromResult(result);
    }

    public Task<string> AddNoteAsync(CreateClientNote note, CancellationToken ct) =>
        Task.FromResult($"note_{Guid.NewGuid():N}");
}
