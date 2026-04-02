# Subagent Research: AG-UI vs A2UI Integration with Microsoft Agent Framework

## Research Topics and Questions

### Topic 1: AG-UI Protocol
- What is the AG-UI protocol in the Microsoft Agent Framework?
- Is AG-UI the same as or related to A2UI?

### Topic 2: A2UI Support in Agent Framework
- Does Microsoft Agent Framework have built-in A2UI support?
- Is there a `Microsoft.Agents.AI.Hosting.A2UI` package?

### Topic 3: Custom Agent Response for A2UI
- How to have Agent Framework generate A2UI-formatted JSON
- Hosting via ASP.NET Core with custom endpoints returning A2UI JSON
- Using RunAsync/RunStreamingAsync patterns

### Topic 4: A2A vs A2UI Relationship
- How A2A, AG-UI, and A2UI relate to each other
- How Agent Framework's existing protocol hosting relates to A2UI integration

---

## Findings

### Topic 1: AG-UI Protocol — ANSWERED

**AG-UI is NOT the same as A2UI.** They are complementary but fundamentally different protocols.

| Aspect | AG-UI | A2UI |
|--------|-------|------|
| Full Name | Agent-Generated UI (by CopilotKit) | Agent to UI (by Google) |
| Type | **Transport protocol** — how agent data travels to frontends | **UI format protocol** — what the UI payload looks like |
| Purpose | Connects agent backends to frontends with real-time streaming, state sync, session management | Declarative JSON describing UI components for platform-agnostic rendering |
| Analogy | The **pipe** | The **content flowing through the pipe** |
| Source | [CopilotKit](https://copilotkit.ai/) / [ag-ui.com](https://ag-ui.com) | [Google](https://github.com/google/A2UI) / [a2ui.org](https://a2ui.org) |
| MS Package | `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore` | **None — no Microsoft package exists** |

**Evidence from a2ui.org ecosystem comparison page:**
> "AG UI is a transport protocol connecting agent backends to frontends with real-time state sync. A2UI is a UI format — the payload that describes what to render. They're complementary: use AG UI as the pipe, A2UI as the content."

**Evidence from a2ui.org transports page:**
> AG-UI is listed as a stable transport for A2UI messages. The page states: "AG UI translates from A2UI messages to AG UI messages, and handles transport and state sync automatically. If you are using AG UI, this should be automatic."

**AG-UI in Microsoft Agent Framework** (from Microsoft Learn docs):
- Package: `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore`
- Services registration: `builder.Services.AddAGUI()`
- Endpoint mapping: `app.MapAGUI("/", agent)`
- Uses Server-Sent Events (SSE) for streaming
- Client package: `Microsoft.Agents.AI.AGUI` provides `AGUIChatClient`
- Supports 7 AG-UI protocol features: Agentic Chat, Backend Tool Rendering, Human in the Loop, Agentic Generative UI, Tool-based Generative UI, Shared State, Predictive State Updates
- AG-UI integration docs explicitly reference CopilotKit as the UI framework

**Key AG-UI Server Code Pattern:**
```csharp
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;
using Microsoft.Extensions.AI;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddAGUI();

AIAgent agent = chatClient.AsIChatClient().AsAIAgent(
    name: "MyAgent",
    instructions: "You are a helpful assistant.");

app.MapAGUI("/", agent);
```

### Topic 2: A2UI Support in Agent Framework — ANSWERED

**Microsoft Agent Framework does NOT have built-in A2UI support.** There is no `Microsoft.Agents.AI.Hosting.A2UI` or `Microsoft.Agents.AI.A2UI` package.

**Evidence from Microsoft Learn integrations page:**
The integrations page lists these protocol integrations:
- A2A (Agent-to-Agent) — `Microsoft.Agents.AI.Hosting.A2A.AspNetCore`
- AG-UI — `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore`
- Azure Functions (Durable)
- OpenAI Endpoints
- No A2UI entry exists

**Evidence from NuGet ecosystem (from prior research):**
Community .NET A2UI packages exist but are NOT from Microsoft:
- `a2ui-net.Core` (0.3.0) — 242 downloads, source repo 404
- `A2UI.Blazor` (0.5.0-preview) — 170 downloads, targets v0.9
- `a2a-net.Extensions.A2UI` (0.21.0) — 672 downloads, A2A protocol extension

**Conclusion:** A2UI integration with Agent Framework must be custom-built. No first-party adapter exists.

### Topic 3: Custom Agent Response for A2UI — ANSWERED

There are **three integration patterns** for generating A2UI from an Agent Framework agent, from most to least aligned with the framework:

#### Pattern A: AG-UI Transport + A2UI Content (Recommended for full-stack)

Use the existing `MapAGUI` hosting to establish the AG-UI transport pipe, then have the agent generate A2UI JSON as structured output (tool-based generative UI). The A2UI spec explicitly states AG-UI is a supported transport.

**Architecture:**
```
Client (CopilotKit + A2UI Renderer)
  ↕ AG-UI protocol (SSE)
Agent Framework (MapAGUI)
  ↕ Agent generates A2UI JSON
LLM (Azure OpenAI)
```

**How it works:**
1. Agent Framework agent is hosted via `MapAGUI`
2. The agent uses LLM structured output (or prompt engineering) to generate A2UI JSONL
3. AG-UI protocol streams the A2UI payload to the client via SSE
4. Client-side A2UI renderer processes the messages and renders native UI

**Implementation sketch:**
```csharp
// Server: Agent Framework with AG-UI hosting
builder.Services.AddAGUI();

AIAgent agent = chatClient.AsIChatClient().AsAIAgent(
    name: "A2UIAgent",
    instructions: """
    You generate A2UI protocol messages. Your responses include A2UI JSON
    for rendering interactive UIs. Follow the A2UI v0.8 specification.
    [A2UI schema and examples injected here]
    """);

app.MapAGUI("/", agent);
```

The A2UI messages can be embedded within AG-UI's Tool-based Generative UI feature (feature #5), where tool calls return A2UI JSON that the client renders.

**Pros:** Leverages existing Agent Framework hosting; uses the officially supported AG-UI transport; CopilotKit provides rich client components; streaming support built-in.

**Cons:** Requires CopilotKit on the client; the A2UI-over-AG-UI translation is described as "automatic" by a2ui.org but detailed integration guides are marked "TODO."

#### Pattern B: A2A Transport + A2UI Extension (For multi-agent systems)

Use the existing `MapA2A` hosting with the A2UI A2A extension. A2UI messages are encoded as A2A `DataPart` objects with `mimeType: "application/json+a2ui"`.

**Architecture:**
```
A2UI Client Renderer
  ↕ A2A protocol (HTTP/JSON-RPC)
Agent Framework (MapA2A)
  ↕ Agent generates A2UI DataParts
LLM (Azure OpenAI)
```

**How it works:**
1. Agent is hosted via `MapA2A`
2. Client activates A2UI extension via `X-A2A-Extensions` header with URI `https://a2ui.org/a2a-extension/a2ui/v0.8`
3. Agent card advertises A2UI capability in `extensions` list with `supportedCatalogIds`
4. Agent responses include A2A `DataPart` objects with A2UI content
5. Client sends `a2uiClientCapabilities` in message metadata

**A2UI in A2A DataPart format:**
```json
{
  "data": {
    "surfaceUpdate": {
      "surfaceId": "main",
      "components": [...]
    }
  },
  "kind": "data",
  "metadata": {
    "mimeType": "application/json+a2ui"
  }
}
```

**AgentCard with A2UI extension:**
```json
{
  "Name": "UI Agent",
  "Description": "Agent generating A2UI interfaces",
  "Version": "1.0",
  "Capabilities": {
    "extensions": [
      {
        "uri": "https://a2ui.org/a2a-extension/a2ui/v0.8",
        "required": false,
        "params": {
          "supportedCatalogIds": [
            "https://a2ui.org/specification/v0_8/standard_catalog_definition.json"
          ]
        }
      }
    ]
  }
}
```

**Implementation with Agent Framework A2A hosting:**
```csharp
// Agent Framework with A2A hosting + A2UI extension
var agent = builder.AddAIAgent("ui-agent",
    instructions: "You generate A2UI protocol messages...");

app.MapA2A(agent, path: "/a2a/ui-agent", agentCard: new()
{
    Name = "UI Agent",
    Description = "Agent generating A2UI interfaces",
    Version = "1.0"
    // A2UI extension capabilities would need to be added
    // to the AgentCard if the A2A hosting supports extensions
});
```

**Pros:** Standards-based; A2UI's A2A extension is fully specified (v0.8 stable); multi-agent interoperability. The community package `a2a-net.Extensions.A2UI` (0.21.0) may provide helpers.

**Cons:** The Agent Framework's `MapA2A` may not expose A2A extension fields in the AgentCard configuration. Custom middleware may be needed to inject A2UI DataParts.

#### Pattern C: Custom REST Endpoint + Shared AI Service (For request/response)

Bypass protocol hosting entirely. Co-host a custom REST endpoint alongside (or instead of) Agent Framework protocol endpoints. The endpoint receives a prompt and returns raw A2UI JSON.

**Architecture:**
```
A2UI Rendering Service / Client
  ↕ Plain HTTP POST (JSON request/response)
Custom REST Endpoint
  ↕ Shared AI Service
LLM (Azure OpenAI)
```

**Implementation:**
```csharp
// Custom REST endpoint returning A2UI JSON
app.MapPost("/api/a2ui", async (A2UIRequest request, A2UIGeneratorService generator) =>
{
    var messages = await generator.GenerateUIAsync(request.Prompt, request.SurfaceId);
    return Results.Json(messages, contentType: "application/json");
});
```

**Pros:** Simplest; no protocol overhead; works with any HTTP client; request/response pattern matches the user's stated requirement.

**Cons:** Loses Agent Framework benefits (session management, conversation state, streaming); doesn't leverage the protocol hosting infrastructure.

### Topic 4: A2A vs A2UI Relationship — ANSWERED

**Protocol Taxonomy:**

| Protocol | Creator | Purpose | Transport? | Content? |
|----------|---------|---------|------------|----------|
| A2A (Agent-to-Agent) | Google | Agent-to-agent communication | ✅ Transport | ✅ Message format |
| A2UI (Agent-to-UI) | Google | Agent-generated UI descriptions | ❌ Not a transport | ✅ UI format |
| AG-UI (Agent-Generated UI) | CopilotKit | Agent-to-frontend connection | ✅ Transport | ❌ Not a UI format |

**Relationship Map:**
- A2UI is a **content format** that can travel over multiple transports
- A2A is one transport for A2UI (via the A2UI A2A Extension)
- AG-UI is another transport for A2UI (native compatibility)
- A2UI can also travel over plain REST, SSE, WebSockets, MCP

**Agent Framework Protocol Hosting:**
- `MapA2A` → hosts A2A protocol → can carry A2UI via A2A Extension
- `MapAGUI` → hosts AG-UI protocol → can carry A2UI natively
- Both are valid transports for A2UI integration

**A2UI's relationship to these transports (from a2ui.org):**

| Transport | A2UI Status | Notes |
|-----------|-------------|-------|
| A2A Protocol | ✅ Stable | Extension spec at `https://a2ui.org/a2a-extension/a2ui/v0.8` |
| AG-UI | ✅ Stable | "Automatic" translation, day-zero compatibility |
| REST API | 📋 Planned | Works as JSON array, but no official spec yet |
| SSE | 💡 Proposed | Natural fit for streaming JSONL |
| WebSockets | 💡 Proposed | Real-time bidirectional |
| MCP | Guide available | [A2UI over MCP](https://a2ui.org/guides/a2ui_over_mcp/) |

---

## Follow-On Questions (Directly Relevant)

1. Does the Agent Framework `MapA2A` AgentCard support A2A extensions (the `extensions` field)? If so, the A2UI A2A extension can be advertised through it.
2. Does the AG-UI CopilotKit client have built-in A2UI renderer support, or does it need a separate A2UI renderer component?
3. What is the `a2a-net.Extensions.A2UI` package's API surface? Does it provide helpers that can integrate with Agent Framework's A2A hosting?

## Clarifying Questions (Cannot Answer Through Research)

1. **Which transport does the user prefer?** The user mentioned "request/response, not streaming" in the existing research. This pushes toward Pattern C (custom REST). But Pattern A (AG-UI) and Pattern B (A2A) offer richer integration. Which is preferred?
2. **Is a client/renderer already chosen?** If using CopilotKit, Pattern A (AG-UI) is natural. If using a custom renderer, Pattern C (REST) or Pattern B (A2A) may be better.
3. **Does the user need multi-agent support?** If agents need to send A2UI to other agents (not just to a UI client), Pattern B (A2A extension) is the right choice.

---

## References

### Microsoft Learn Documentation
- [Agent Framework Integrations Overview](https://learn.microsoft.com/en-us/agent-framework/integrations/)
- [A2A Integration](https://learn.microsoft.com/en-us/agent-framework/integrations/a2a)
- [AG-UI Integration Overview](https://learn.microsoft.com/en-us/agent-framework/integrations/ag-ui/)
- [AG-UI Getting Started](https://learn.microsoft.com/en-us/agent-framework/integrations/ag-ui/getting-started)

### A2UI Protocol Documentation
- [A2UI Protocol v0.8 Specification](https://a2ui.org/specification/v0.8-a2ui/)
- [A2UI A2A Extension Specification v0.8](https://a2ui.org/specification/v0.8-a2a-extension/)
- [What is A2UI?](https://a2ui.org/introduction/what-is-a2ui/)
- [A2UI Transports](https://a2ui.org/concepts/transports/)
- [A2UI Agent Development Guide](https://a2ui.org/guides/agent-development/)
- [A2UI Ecosystem Comparison](https://a2ui.org/introduction/agent-ui-ecosystem/)
- [A2UI GitHub Repository](https://github.com/google/A2UI)

### Agent Framework Repository
- [Microsoft Agent Framework GitHub](https://github.com/microsoft/agent-framework)

### Prior Research
- .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md — comprehensive prior research on A2UI protocol, .NET packages, and implementation patterns

### NuGet Packages
- [Microsoft.Agents.AI.Hosting.AGUI.AspNetCore](https://www.nuget.org/packages/Microsoft.Agents.AI.Hosting.AGUI.AspNetCore) — AG-UI hosting
- [Microsoft.Agents.AI.AGUI](https://www.nuget.org/packages/Microsoft.Agents.AI.AGUI) — AG-UI client
- [Microsoft.Agents.AI.Hosting.A2A.AspNetCore](https://www.nuget.org/packages/Microsoft.Agents.AI.Hosting.A2A.AspNetCore) — A2A hosting
- [a2a-net.Extensions.A2UI](https://www.nuget.org/packages/a2a-net.Extensions.A2UI) — Community A2A A2UI extension
