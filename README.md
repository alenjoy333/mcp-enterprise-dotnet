# NorthwindBank MCP Reference Solution

Companion code for the white paper **_Productionizing the Model Context Protocol: A .NET Architect's Field Guide to Enterprise-Grade AI Integration_** by **Alen Joy** (May 2026).

This solution implements the running case study from the paper — *NorthwindBank's RM Copilot* — as a small but production-shaped MCP stack on .NET 9 / .NET Aspire. It is deliberately illustrative: every project maps to a chapter of the paper and is small enough to read in an afternoon.

> ⚠️ **Not a production system.** Backends are stubbed, secrets are placeholders, and policies use sample tenants. Adapt to your own controls before any production use.

---

## Solution map

| Project / asset                         | Type            | Paper chapter | What it shows                                                       |
|-----------------------------------------|-----------------|---------------|---------------------------------------------------------------------|
| `src/McpNorthwind.AppHost`              | .NET Aspire     | Ch. 8         | Local orchestration of gateway + MCP server + sample host           |
| `src/McpNorthwind.ServiceDefaults`      | Class library   | Ch. 8, 12     | Shared OTel, health checks, resilience defaults                     |
| `src/McpNorthwind.Mcp.Crm`              | ASP.NET Core    | Ch. 10        | Reference MCP server: tools, resources, authz, audit                |
| `src/McpNorthwind.Gateway.Sidecar`      | ASP.NET Core    | Ch. 9         | Policy sidecar with `/evaluate` + `/classify-output`                |
| `src/McpNorthwind.Catalogue`            | Class library   | Ch. 13        | Loads & validates the YAML server catalogue                         |
| `src/McpNorthwind.Host.RMCopilot`       | Console / API   | Ch. 11        | Sample host using `Microsoft.Extensions.AI` + Semantic Kernel       |
| `tests/McpNorthwind.Mcp.Crm.Tests`      | xUnit           | Ch. 10, 13    | Contract & authorization tests for tools                            |
| `tests/McpNorthwind.Mcp.Crm.Evals`      | xUnit           | Ch. 13        | Tool-selection eval harness                                         |
| `catalogue/nb.crm.v2.yaml`              | Manifest        | Ch. 13        | Example server-catalogue manifest                                   |
| `infra/apim/mcp-policies.xml`           | APIM policy     | Ch. 9 §9.3    | API Management policy for the MCP gateway                           |
| `docs/architecture.md`                  | Documentation   | Ch. 8         | Logical and deployment diagrams                                     |

---

## Prerequisites

- [.NET 9 SDK](https://dot.net) (pinned in `global.json`)
- [.NET Aspire workload](https://learn.microsoft.com/dotnet/aspire/fundamentals/setup-tooling): `dotnet workload install aspire`
- An OpenID Connect identity provider (Entra ID recommended) — sample configuration is in `appsettings.Development.json`
- *(Optional)* Azure Application Insights connection string for OTel export

---

## Running locally

```bash
# 1. Restore + build
dotnet restore
dotnet build

# 2. Launch via Aspire (starts gateway, MCP server, sample host)
dotnet run --project src/McpNorthwind.AppHost
```

The Aspire dashboard surfaces logs, traces, and metrics for every project. The MCP server is exposed at `http://localhost:5081/mcp` (Streamable HTTP).

### Connecting an MCP client

Add the server to any MCP-compatible client (Claude Desktop, VS Code, Copilot Studio, custom hosts) using:

```json
{
  "mcpServers": {
    "nb.crm": {
      "type": "http",
      "url": "http://localhost:5081/mcp"
    }
  }
}
```

---

## Repository conventions

- **Central Package Management** via `Directory.Packages.props` — pin all versions in one place.
- **`Directory.Build.props`** enables nullable, implicit usings, latest C#, and treats warnings as errors in `Release`.
- **`.editorconfig`** enforces 4-space indent for C#, 2-space for YAML/JSON.

---

## License

MIT — see `LICENSE`.

## Citation

> Joy, A. *Productionizing the Model Context Protocol: A .NET Architect's Field Guide to Enterprise-Grade AI Integration.* Version 1.0, May 2026.
