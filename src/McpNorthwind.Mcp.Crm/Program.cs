// NorthwindBank CRM — reference MCP server.
// Paper reference: Chapter 10 (server implementation patterns) and Chapter 7 (identity).
//
// What this demonstrates:
//   • OAuth 2.1 resource server with audience binding (RFC 8707)
//   • Tools exposed via [McpServerTool] with strict JSON schema
//   • Per-tool authorization policy (scope + role + transactional consent)
//   • Structured audit log for every tool invocation
//   • OpenTelemetry GenAI activity tags
//   • Output classification via the policy sidecar

using McpNorthwind.Mcp.Crm.Auth;
using McpNorthwind.Mcp.Crm.Tools;
using McpNorthwind.ServiceDefaults;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;
using ModelContextProtocol.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// 1) Identity ----------------------------------------------------------------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("EntraId"));

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthPolicies.ReadClient, p =>
        p.RequireAuthenticatedUser()
         .RequireClaim("scp", "nb.crm.client.read"))
    .AddPolicy(AuthPolicies.WriteClient, p =>
        p.RequireAuthenticatedUser()
         .RequireClaim("scp", "nb.crm.client.write")
         .AddRequirements(new TransactionalConsentRequirement()))
    .AddPolicy(AuthPolicies.PortfolioRead, p =>
        p.RequireAuthenticatedUser()
         .RequireClaim("scp", "nb.crm.portfolio.read"));

builder.Services.AddSingleton<IAuthorizationHandler, TransactionalConsentHandler>();

// 2) Domain services (stubs) -------------------------------------------------
builder.Services.AddSingleton<ICrmRepository, FakeCrmRepository>();
builder.Services.AddSingleton<IAuditSink, ConsoleAuditSink>();
builder.Services.AddHttpClient<IPolicySidecarClient, PolicySidecarClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Policy:BaseUrl"] ?? "http://localhost:5099");
    c.Timeout = TimeSpan.FromSeconds(2);
});

// 3) MCP server --------------------------------------------------------------
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();           // discovers [McpServerTool] in Tools/*.cs

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();

// Mount the MCP endpoint behind auth. The Streamable HTTP transport multiplexes
// JSON-RPC over a single POST endpoint.
app.MapMcp("/mcp")
   .RequireAuthorization();

app.Run();
