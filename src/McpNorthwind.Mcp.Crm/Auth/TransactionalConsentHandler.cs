// Transactional consent — paper Chapter 7 §7.4.
// Write tools require BOTH an OAuth scope AND a short-lived consent claim
// issued for *this specific operation* (mitigates the confused-deputy problem).
// The consent token is normally produced by an incremental-consent prompt
// in the host. For the sample we just look for a `consent_op` claim.

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace McpNorthwind.Mcp.Crm.Auth;

public sealed class TransactionalConsentRequirement : IAuthorizationRequirement;

public sealed class TransactionalConsentHandler(IHttpContextAccessor http)
    : AuthorizationHandler<TransactionalConsentRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TransactionalConsentRequirement requirement)
    {
        // The MCP tool name is added to HttpContext.Items by the MCP middleware
        // (see Tools/ToolNameMiddleware for the sample wiring).
        var ctx = http.HttpContext;
        var toolName = ctx?.Items["mcp.tool_name"] as string;
        if (toolName is null)
        {
            return Task.CompletedTask;
        }

        var consentOp = context.User.FindFirstValue("consent_op");
        if (string.Equals(consentOp, toolName, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
