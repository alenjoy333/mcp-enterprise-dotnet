# Architecture overview

This document supplements *Chapter 8 — Reference architecture* of the white paper.

## Logical view

```mermaid
flowchart LR
    user[Relationship manager] -->|chat| host[RM Copilot host]
    host -->|JSON-RPC over Streamable HTTP| apim[APIM MCP gateway]
    apim -->|/evaluate, /classify-output| sidecar[Policy sidecar]
    apim -->|forward| server[NorthwindBank CRM MCP server]
    server --> crmdb[(CRM system)]
    server --> audit[(Audit log)]
    server --> otel[(OpenTelemetry collector)]
```

## Deployment view (local — Aspire)

```mermaid
flowchart LR
    apphost[McpNorthwind.AppHost]
    apphost -. orchestrates .-> sidecar[policy-sidecar :5099]
    apphost -. orchestrates .-> crm[mcp-crm-server :5081]
    apphost -. orchestrates .-> copilot[rm-copilot :5180]
    copilot -->|HTTP /mcp| crm
    crm -->|HTTP /evaluate, /classify-output| sidecar
```

## Request flow — tool call

```mermaid
sequenceDiagram
    autonumber
    participant U as User
    participant H as Host (RM Copilot)
    participant G as APIM Gateway
    participant P as Policy Sidecar
    participant S as MCP Server (nb.crm)

    U->>H: "Show portfolios for NB-0001"
    H->>G: POST /mcp tools/call (Bearer token)
    G->>P: POST /evaluate
    P-->>G: { allow: true }
    G->>S: tools/call nb.crm.portfolio.list
    S-->>G: { content: [...] }
    G->>P: POST /classify-output
    P-->>G: { classification: "public" }
    G-->>H: tool result
    H-->>U: rendered answer
```

## Key invariants

1. **Every tool call** is preceded by a sidecar `/evaluate` decision.
2. **Every tool output** is post-processed by `/classify-output` before reaching the host.
3. **Every tool method** declares an `[Authorize(Policy=…)]` mapped to an OAuth scope.
4. **Every write tool** additionally requires a transactional-consent claim.
5. **Every invocation** emits a structured audit record and an OpenTelemetry activity tagged with `gen_ai.tool.name`.
