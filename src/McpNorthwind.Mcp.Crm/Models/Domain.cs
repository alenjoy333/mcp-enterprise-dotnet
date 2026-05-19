namespace McpNorthwind.Mcp.Crm.Models;

public sealed record ClientId(string Value)
{
    public override string ToString() => Value;
}

public sealed record ClientSummary(
    string ClientId,
    string LegalName,
    string SegmentCode,
    string RelationshipManagerId,
    string Status,
    DateOnly OnboardedOn);

public sealed record Portfolio(
    string PortfolioId,
    string ClientId,
    decimal AumUsd,
    decimal YtdReturnPct,
    string BaseCurrency,
    DateOnly AsOf);

public sealed record CreateClientNote(
    string ClientId,
    string AuthorEmployeeId,
    string Body,
    string? Category);
