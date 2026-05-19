// AppHost — orchestrates the local reference stack with .NET Aspire.
// Paper reference: Chapter 8 (reference architecture deployment view).
//
// Topology:
//   policy-sidecar  →  receives /evaluate + /classify-output from the gateway
//   mcp-crm-server  →  the reference MCP server (NorthwindBank CRM)
//   rm-copilot      →  sample host that consumes mcp-crm-server

var builder = DistributedApplication.CreateBuilder(args);

var policySidecar = builder.AddProject<Projects.McpNorthwind_Gateway_Sidecar>("policy-sidecar")
    .WithHttpEndpoint(port: 5099, name: "policy");

var crm = builder.AddProject<Projects.McpNorthwind_Mcp_Crm>("mcp-crm-server")
    .WithHttpEndpoint(port: 5081, name: "mcp")
    .WithReference(policySidecar)
    .WithEnvironment("Policy__BaseUrl", policySidecar.GetEndpoint("policy"));

builder.AddProject<Projects.McpNorthwind_Host_RMCopilot>("rm-copilot")
    .WithReference(crm)
    .WithEnvironment("Mcp__Servers__nb_crm__Url", crm.GetEndpoint("mcp"));

builder.Build().Run();
