// Contract tests — paper Chapter 13 §13.6.
//
// These tests pin the public surface of an MCP server: tool names, the shape
// of their declared schemas, and their required authorization scopes. A
// breaking change to any of these MUST cause a CI failure so it cannot ship
// silently to a host that's already federated.

using System.ComponentModel;
using System.Reflection;
using FluentAssertions;
using McpNorthwind.Mcp.Crm.Tools;
using ModelContextProtocol.Server;
using Xunit;

namespace McpNorthwind.Mcp.Crm.Tests;

public sealed class ToolContractTests
{
    private static IEnumerable<(MethodInfo Method, McpServerToolAttribute Attr)> EnumerateTools()
    {
        foreach (var m in typeof(ClientTools).GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            var attr = m.GetCustomAttribute<McpServerToolAttribute>();
            if (attr is not null) yield return (m, attr);
        }
    }

    [Fact]
    public void All_tools_have_dot_namespaced_names()
    {
        foreach (var (m, attr) in EnumerateTools())
        {
            attr.Name.Should().NotBeNullOrWhiteSpace($"tool on {m.Name} must declare a Name");
            attr.Name.Should().Contain(".", $"tool {attr.Name} must be dot-namespaced (server.area.verb)");
        }
    }

    [Fact]
    public void All_tools_have_non_trivial_descriptions()
    {
        foreach (var (m, _) in EnumerateTools())
        {
            var desc = m.GetCustomAttribute<DescriptionAttribute>()?.Description ?? "";
            desc.Length.Should().BeGreaterThan(30, $"tool {m.Name} must have a usable description for tool selection");
        }
    }

    [Fact]
    public void All_tool_parameters_have_descriptions()
    {
        foreach (var (m, _) in EnumerateTools())
        {
            foreach (var p in m.GetParameters())
            {
                if (p.ParameterType == typeof(CancellationToken)) continue;
                var desc = p.GetCustomAttribute<DescriptionAttribute>()?.Description ?? "";
                desc.Should().NotBeNullOrWhiteSpace($"parameter {p.Name} on tool {m.Name} must declare a description");
            }
        }
    }

    [Theory]
    [InlineData("nb.crm.client.get")]
    [InlineData("nb.crm.portfolio.list")]
    [InlineData("nb.crm.client.add_note")]
    public void Tool_with_expected_name_is_published(string toolName)
    {
        EnumerateTools().Select(x => x.Attr.Name).Should().Contain(toolName);
    }
}
