// Authorization tests — paper Chapter 7 §7.3.
//
// Tools must be unreachable without their required scope.

using System.Reflection;
using FluentAssertions;
using McpNorthwind.Mcp.Crm.Auth;
using McpNorthwind.Mcp.Crm.Tools;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace McpNorthwind.Mcp.Crm.Tests;

public sealed class ToolAuthorizationTests
{
    [Theory]
    [InlineData(nameof(ClientTools.GetClient),       AuthPolicies.ReadClient)]
    [InlineData(nameof(ClientTools.ListPortfolios),  AuthPolicies.PortfolioRead)]
    [InlineData(nameof(ClientTools.AddClientNote),   AuthPolicies.WriteClient)]
    public void Tool_method_declares_expected_authorization_policy(string methodName, string expectedPolicy)
    {
        var method = typeof(ClientTools).GetMethod(methodName)!;
        var authz = method.GetCustomAttribute<AuthorizeAttribute>();

        authz.Should().NotBeNull($"tool {methodName} must declare [Authorize]");
        authz!.Policy.Should().Be(expectedPolicy, $"tool {methodName} must require policy {expectedPolicy}");
    }
}
