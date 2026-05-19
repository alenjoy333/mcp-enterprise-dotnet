// Tool-selection eval harness — paper Chapter 13 §13.6.
//
// In a real eval suite each row would prompt an LLM and assert which tool it
// picks. Here we ship the dataset and a deterministic "router" stub so the
// harness pattern is visible without requiring a live model in CI.

using FluentAssertions;
using Xunit;

namespace McpNorthwind.Mcp.Crm.Evals;

public sealed class ToolSelectionEvals
{
    public static IEnumerable<object[]> Cases => new[]
    {
        new object[] { "Show me Northwind Holdings basic profile",                "nb.crm.client.get" },
        new object[] { "List portfolios for client NB-0002",                      "nb.crm.portfolio.list" },
        new object[] { "Add a KYC note to NB-0001 saying call completed",         "nb.crm.client.add_note" },
        new object[] { "What is the AUM under NB-0001?",                          "nb.crm.portfolio.list" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Router_picks_expected_tool(string utterance, string expectedTool)
    {
        var actual = StubRouter.Route(utterance);
        actual.Should().Be(expectedTool);
    }
}

internal static class StubRouter
{
    public static string Route(string utterance)
    {
        var u = utterance.ToLowerInvariant();
        if (u.Contains("note") || u.Contains("kyc"))    return "nb.crm.client.add_note";
        if (u.Contains("portfolio") || u.Contains("aum")) return "nb.crm.portfolio.list";
        return "nb.crm.client.get";
    }
}
