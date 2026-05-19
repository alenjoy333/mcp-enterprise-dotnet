// Catalogue validation tests — paper Chapter 13 §13.1.

using FluentAssertions;
using McpNorthwind.Catalogue;
using Xunit;

namespace McpNorthwind.Mcp.Crm.Tests;

public sealed class CatalogueServiceTests
{
    [Fact]
    public void Valid_catalogue_loads()
    {
        var yaml = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "nb.crm.v2.yaml"));
        var entry = new CatalogueService().Load(yaml);

        entry.Id.Should().Be("nb.crm");
        entry.Version.Should().Be("2.0.0");
        entry.Tools.Should().NotBeEmpty();
        entry.Tools.Should().OnlyContain(t => t.Authorization!.Scopes.Count > 0);
    }

    [Fact]
    public void Catalogue_without_owner_throws()
    {
        var bad = """
            id: nb.crm
            version: 2.0.0
            tools:
              - name: nb.crm.client.get
                description: A description that is long enough.
                authorization: { scopes: [nb.crm.client.read] }
            """;
        Action act = () => new CatalogueService().Load(bad);
        act.Should().Throw<InvalidOperationException>().WithMessage("*owner*");
    }
}
