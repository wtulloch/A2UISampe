<!-- markdownlint-disable-file -->
# Task Research: A2UI Protocol with Microsoft Agent Framework

Build an ASP.NET Core solution that uses the A2UI (Agent-to-UI) protocol to generate UI instructions from an AI agent built with Microsoft Agent Framework (the AI agent framework at `microsoft/agent-framework`, NOT the M365 Agents SDK). The UI instructions are consumed by another service to render UI. Communication must use request/response, not streaming.

## Task Implementation Requests

* Integrate A2UI protocol for generating structured UI instructions
* Use Microsoft Agent Framework (`Microsoft.Agents.AI.*` packages) for the AI agent backend
* Implement request/response communication (not streaming/SSE)
* Produce A2UI JSON payloads consumable by a separate rendering service

## Scope and Success Criteria

* Scope: .NET 10 ASP.NET Core API that hosts a Microsoft Agent Framework AI agent, returning A2UI-formatted UI instructions in request/response mode
* Assumptions:
  * Target framework is .NET 10 (per existing project)
  * A2UI v0.8 stable specification
  * Microsoft Agent Framework 1.0.0-rc5 (prerelease)
  * Azure OpenAI or OpenAI as LLM provider
  * No Azure Bot Service authentication required (this is NOT the M365 Agents SDK)
* Success Criteria:
  * AI agent processes inbound prompts and returns A2UI UI instructions
  * Response format conforms to A2UI v0.8 specification
  * Communication is synchronous request/response
  * Solution is structured for a separate rendering service to consume A2UI payloads

## Outline

1. A2UI Protocol Overview & Schema
2. Microsoft Agent Framework Setup (correct framework)
3. Protocol Taxonomy: A2A vs AG-UI vs A2UI
4. Integration Architecture Options
5. Request/Response Transport Pattern
6. Implementation Details & Code Examples
7. Alternatives Analysis & Selected Approach

## Potential Next Research

* Azure OpenAI structured output for LLM-driven A2UI generation
* A2UI v0.9 evolution path (renames messages, adds client-side functions)
* Custom component catalogs beyond the v0.8 standard 17 components
* A2A extension for A2UI — multi-agent A2UI scenarios via `MapA2A`
* AG-UI transport as alternative pipe for A2UI content (streaming scenario)
* Agent Framework workflows for multi-step UI generation
* `a2a-net.Extensions.A2UI` (0.21.0) package for A2A+A2UI bridge

## Research Executed

### File Analysis

* Program.cs (lines 1-26): Minimal ASP.NET Core Web API with OpenAPI, .NET 10, no agents configured
* A2UISampe.csproj (lines 1-14): .NET 10 SDK Web project with `net10.0` TFM, only `Microsoft.AspNetCore.OpenApi` (10.0.4) package
* appsettings.json: Standard logging config, no agent or AI settings
* launchSettings.json: HTTP on 5105, HTTPS on 7273

### Code Search Results

* No existing A2UI, agent, or AI-related code in the workspace — greenfield project

### External Research

#### A2UI Protocol — Subagent Research
* Tool: Web fetch + GitHub search
  * A2UI = "Agent to UI" — open declarative UI protocol by Google (Apache 2.0, CopilotKit contributions)
  * Official site: https://a2ui.org/, repo: https://github.com/google/A2UI
  * v0.8 stable (production), v0.9 draft
    * Source: [A2UI Specification](https://a2ui.org/specification/v0.8-a2ui/)

#### A2UI Message Format — Subagent Research
* Tool: Web fetch of specification pages
  * 4 server-to-client message types: `surfaceUpdate`, `dataModelUpdate`, `beginRendering`, `deleteSurface`
  * 2 client-to-server message types: `userAction`, `error`
  * Communication via JSONL (JSON Lines)
  * Adjacency list model — flat component list with ID references (not nested trees)
  * Transport-agnostic design; REST transport officially "Planned" but works via JSON array batch
    * Source: [A2UI Messages Reference](https://a2ui.org/reference/messages/)

#### A2UI Standard Component Catalog — Subagent Research
* Tool: Web fetch of catalog definition
  * 17 standard components across 4 categories:
    * Layout: Row, Column, List
    * Display: Text, Image, Icon, Divider, Video, AudioPlayer
    * Interactive: Button, TextField, CheckBox, Slider, DateTimeInput, MultipleChoice
    * Container: Card, Modal, Tabs
  * BoundValue object for data binding: `literalString`, `literalNumber`, `literalBoolean`, `path`
    * Source: [A2UI Components](https://a2ui.org/reference/components/)

#### A2UI .NET Packages — Subagent Research
* Tool: NuGet search + GitHub search
  * `a2ui-net.Core` (0.3.0) — Core abstractions, .NET 10, Apache-2.0, 242 downloads, source repo 404
  * `A2UI.Blazor` (0.5.0-preview) — Blazor renderer + server helpers, .NET 10, MIT, 170 downloads
    * Exposes `ComponentBuilder` fluent API, `A2UIStreamWriter`, `IA2UIAgent` interface
    * Targets v0.9 (message name differences from v0.8)
  * `a2a-net.Extensions.A2UI` (0.21.0) — A2A protocol A2UI extension, .NET 10, 672 downloads
    * Source: [NuGet Registry](https://www.nuget.org/packages?q=a2ui)

#### Microsoft Agent Framework (AI) — Subagent Research (CORRECTED)
* Tool: GitHub fetch + NuGet search + Microsoft Learn + best practices tool
  * **CRITICAL**: This is the AI Agent Framework at `microsoft/agent-framework` (successor to Semantic Kernel + AutoGen), NOT the M365 Agents SDK at `microsoft/Agents-for-net`
  * Repository: https://github.com/microsoft/agent-framework
  * Documentation: https://learn.microsoft.com/en-us/agent-framework/
  * Status: Public Preview (1.0.0-rc5)
  * Core NuGet packages (all 1.0.0-rc5 prerelease):
    * `Microsoft.Agents.AI` — core functionality
    * `Microsoft.Agents.AI.Abstractions` — `AIAgent` base class, `AgentResponse`
    * `Microsoft.Agents.AI.OpenAI` — Azure OpenAI / OpenAI `.AsAIAgent()` extensions
    * `Microsoft.Agents.AI.AzureAI` — Foundry agent support
    * `Microsoft.Agents.AI.Workflows` — graph-based multi-agent orchestration
  * Hosting packages (1.0.0-preview):
    * `Microsoft.Agents.AI.Hosting.A2A.AspNetCore` — A2A protocol hosting (`MapA2A`)
    * `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore` — AG-UI protocol hosting (`MapAGUI`)
  * Agent class: `AIAgent` base class, primary impl `ChatClientAgent` via `.AsAIAgent()` extension
  * Core method: `agent.RunAsync(messages)` → `AgentResponse`, `agent.RunAsync<T>()` → structured output
  * Tools: `AIFunctionFactory.Create()` from `Microsoft.Extensions.AI`
    * Source: [Agent Framework Overview](https://learn.microsoft.com/en-us/agent-framework/overview/agent-framework-overview)

#### Protocol Taxonomy — Subagent Research
* Tool: Web fetch of a2ui.org and Microsoft Learn
  * AG-UI (by CopilotKit) = transport protocol connecting agent backends to frontends (the "pipe")
  * A2UI (by Google) = declarative UI format describing what to render (the "content")
  * A2A (by Google) = agent-to-agent communication protocol
  * A2UI can ride on AG-UI, A2A, REST, SSE, WebSocket, or MCP as transport
  * Agent Framework has `MapA2A` and `MapAGUI` hosting — A2UI rides on top of either
  * No `Microsoft.Agents.AI.Hosting.A2UI` package exists — A2UI integration is custom
    * Source: [A2UI Transports](https://a2ui.org/concepts/transports/), [Agent Framework Integrations](https://learn.microsoft.com/en-us/agent-framework/integrations/)

### Project Conventions

* .NET 10, C#, ASP.NET Core minimal API pattern
* OpenAPI enabled for development
* User secrets configured (ID: 01460791-a4af-4775-b198-3f028fbc2920)

## Key Discoveries

### CRITICAL: Two Different Microsoft "Agents" SDKs

| Aspect | Microsoft Agent Framework (CORRECT) | M365 Agents SDK (NOT this) |
|--------|--------------------------------------|---------------------------|
| **Repository** | `microsoft/agent-framework` | `microsoft/Agents-for-net` |
| **Purpose** | AI agent building & orchestration | Bot/agent channel hosting (Teams/M365) |
| **NuGet Prefix** | `Microsoft.Agents.AI.*` | `Microsoft.Agents.Hosting.*`, `Microsoft.Agents.Builder.*` |
| **Base Class** | `AIAgent` | `AgentApplication` |
| **Core API** | `RunAsync()` → `AgentResponse` | `OnActivity()`, `ITurnContext`, `IActivity` |
| **Agent Creation** | `.AsAIAgent()` on `ChatClient`/`IChatClient` | `new AgentApplication(options)` |
| **Hosting** | `MapA2A()`, `MapAGUI()`, Azure Functions | Azure Bot Service HTTP adapter |
| **AI Integration** | First-class (`IChatClient`, LLM function tools) | Bring-your-own |
| **Lineage** | Semantic Kernel + AutoGen successor | Bot Framework v4 successor |

### Project Structure

The workspace is a greenfield .NET 10 ASP.NET Core Web API project with no existing agent or A2UI code. The project uses minimal API pattern with OpenAPI support.

### A2UI Protocol Architecture

A2UI is a **declarative UI protocol** — agents send JSON component descriptions, not executable code. Three decoupled layers:

1. **Component Tree** (structure) — defined by `surfaceUpdate` messages
2. **Data Model** (state) — managed by `dataModelUpdate` messages
3. **Widget Registry** (rendering) — client-side mapping of component types to native widgets

The **adjacency list model** is the key design choice: components are a flat list with ID references, not nested trees. This is intentionally LLM-friendly — models can generate components incrementally without tracking tree depth.

### Protocol Taxonomy: A2A vs AG-UI vs A2UI

| Protocol | Creator | Type | Agent Framework Support |
|----------|---------|------|------------------------|
| **A2A** (Agent-to-Agent) | Google | Transport + Message format | `MapA2A()` — built-in |
| **AG-UI** (Agent-Generated UI) | CopilotKit | Transport (the "pipe") | `MapAGUI()` — built-in |
| **A2UI** (Agent-to-UI) | Google | UI Content format (the "content") | **None — must be custom** |

A2UI rides *on top of* A2A or AG-UI as content. They are complementary:
- AG-UI is the pipe, A2UI is the content flowing through the pipe
- A2A can carry A2UI via the A2UI A2A Extension (`DataPart` with `mimeType: "application/json+a2ui"`)

### Request/Response Transport

A2UI is transport-agnostic. While the primary design is streaming (JSONL/SSE), request/response works by returning a **JSON array** of A2UI messages:

```json
[
  {"surfaceUpdate": {"surfaceId": "main", "components": [...]}},
  {"dataModelUpdate": {"surfaceId": "main", "contents": [...]}},
  {"beginRendering": {"surfaceId": "main", "root": "root"}}
]
```

Message ordering: `surfaceUpdate` → `dataModelUpdate` → `beginRendering` (beginRendering must come last).

### Microsoft Agent Framework + A2UI Integration

No direct A2UI integration exists in the Agent Framework. Integration options:

1. **Custom REST endpoint** wrapping `agent.RunAsync()` — returns A2UI JSON directly
2. **A2A hosting** (`MapA2A`) with A2UI A2A Extension — A2UI as DataParts in A2A messages
3. **AG-UI hosting** (`MapAGUI`) with A2UI content — streaming, not request/response

For **request/response** requirement, options 1 and 2 are viable. Option 3 is streaming-first.

### Agent Framework Agent Creation Pattern

```csharp
// Create an AI agent from Azure OpenAI
AIAgent agent = new AzureOpenAIClient(new Uri(endpoint), new DefaultAzureCredential())
    .GetChatClient(deploymentName)
    .AsAIAgent(instructions: "...", name: "UIAgent");

// Non-streaming: request/response
AgentResponse response = await agent.RunAsync("Show me a booking form");
string text = response.Text;  // LLM response text

// Structured output: get typed response
AgentResponse<A2UIBatch> response = await agent.RunAsync<A2UIBatch>("Show form");
A2UIBatch batch = response.Result;

// Function tools
AIAgent agent = chatClient.AsAIAgent(
    instructions: "...",
    tools: [AIFunctionFactory.Create(GetBookingForm)]);
```

### .NET A2UI Package Ecosystem

The .NET A2UI ecosystem is very new (all packages under 700 downloads):
- `a2ui-net.Core` — source repo is 404, cannot verify API surface
- `A2UI.Blazor` — targets v0.9 (not v0.8), primarily a Blazor renderer with some server helpers
- `a2a-net.Extensions.A2UI` — A2A protocol extension, not direct REST

Given the immaturity, **hand-crafting A2UI JSON with strongly-typed C# models and `System.Text.Json`** provides maximum control and avoids dependency on unstable packages.

### Complete Examples

#### A2UI Batch Response — Booking Form

```json
[
  {
    "surfaceUpdate": {
      "surfaceId": "booking",
      "components": [
        {"id": "root", "component": {"Column": {"children": {"explicitList": ["title", "form-card"]}}}},
        {"id": "title", "component": {"Text": {"text": {"literalString": "Book a Table"}, "usageHint": "h2"}}},
        {"id": "form-card", "component": {"Card": {"child": "form-content"}}},
        {"id": "form-content", "component": {"Column": {"children": {"explicitList": ["name-field", "date-field", "submit-btn"]}}}},
        {"id": "name-field", "component": {"TextField": {"label": {"literalString": "Your Name"}, "text": {"path": "/booking/name", "literalString": ""}}}},
        {"id": "date-field", "component": {"DateTimeInput": {"value": {"path": "/booking/date"}, "enableDate": true, "enableTime": true}}},
        {"id": "submit-btn", "component": {"Button": {"child": "submit-text", "primary": true, "action": {"name": "submit_booking"}}}},
        {"id": "submit-text", "component": {"Text": {"text": {"literalString": "Book Now"}}}}
      ]
    }
  },
  {"dataModelUpdate": {"surfaceId": "booking", "contents": [{"key": "booking", "valueMap": [{"key": "name", "valueString": ""}]}]}},
  {"beginRendering": {"surfaceId": "booking", "root": "root"}}
]
```

#### Agent Framework Agent with A2UI Function Tool

```csharp
// Define a function tool that generates A2UI
[Description("Generate a booking form UI")]
static List<object> GetBookingForm(
    [Description("Surface ID for the UI")] string surfaceId)
{
    return new List<object>
    {
        new { surfaceUpdate = new { surfaceId, components = new object[] {
            new { id = "root", component = new { Column = new { children = new { explicitList = new[] { "title", "name-field", "submit-btn" } } } } },
            new { id = "title", component = new { Text = new { text = new { literalString = "Book a Table" }, usageHint = "h2" } } },
            new { id = "name-field", component = new { TextField = new { label = new { literalString = "Your Name" }, text = new { path = "/booking/name" } } } },
            new { id = "submit-btn", component = new { Button = new { child = "submit-text", primary = true, action = new { name = "submit_booking" } } } },
            new { id = "submit-text", component = new { Text = new { text = new { literalString = "Book Now" } } } }
        } } },
        new { dataModelUpdate = new { surfaceId, contents = Array.Empty<object>() } },
        new { beginRendering = new { surfaceId, root = "root" } }
    };
}

// Create agent with A2UI tool
AIAgent agent = chatClient.AsAIAgent(
    name: "UIAgent",
    instructions: "You help users by generating UI forms. Use the GetBookingForm tool when users ask for a booking interface.",
    tools: [AIFunctionFactory.Create(GetBookingForm)]);
```

### API and Schema Documentation

#### A2UI v0.8 JSON Schemas
* Server-to-client envelope: https://a2ui.org/specification/v0_8/server_to_client.json
* Standard catalog: https://a2ui.org/specification/v0_8/standard_catalog_definition.json
* Resolved schema: server_to_client_with_standard_catalog.json

#### Microsoft Agent Framework APIs
* `AIAgent` — base class for all agents (from `Microsoft.Agents.AI.Abstractions`)
* `ChatClientAgent` — primary implementation wrapping `IChatClient`
* `.AsAIAgent()` extension — creates agent from `ChatClient` or `IChatClient`
* `agent.RunAsync(messages)` → `AgentResponse` — non-streaming execution
* `agent.RunAsync<T>(prompt)` → `AgentResponse<T>` — structured output
* `agent.RunStreamingAsync()` → `IAsyncEnumerable<AgentResponseUpdate>` — streaming
* `AIFunctionFactory.Create()` — create function tools from methods
* `builder.AddAIAgent()` — DI registration for hosting
* `app.MapA2A()` — A2A protocol endpoint mapping
* `app.MapAGUI()` — AG-UI protocol endpoint mapping
* `AgentResponse.Text` — aggregated text result
* `AgentResponse.Messages` — all content (tool calls, reasoning, etc.)

### Configuration Examples

#### NuGet Packages Required

```xml
<!-- Microsoft Agent Framework (AI) -->
<PackageReference Include="Microsoft.Agents.AI.OpenAI" Version="1.0.0-rc5" />
<PackageReference Include="Microsoft.Agents.AI" Version="1.0.0-rc5" />

<!-- For A2A hosting (if using A2A transport) -->
<PackageReference Include="Microsoft.Agents.AI.Hosting.A2A.AspNetCore" Version="1.0.0-preview.*" />

<!-- Azure OpenAI client -->
<PackageReference Include="Azure.AI.OpenAI" Version="2.*" />
<PackageReference Include="Azure.Identity" Version="1.*" />

<!-- Microsoft.Extensions.AI -->
<PackageReference Include="Microsoft.Extensions.AI" Version="9.*" />
<PackageReference Include="Microsoft.Extensions.AI.OpenAI" Version="9.*" />
```

#### appsettings.json Configuration

```json
{
  "Logging": { "LogLevel": { "Default": "Information" } },
  "AllowedHosts": "*",
  "AzureOpenAI": {
    "Endpoint": "https://<your-resource>.openai.azure.com/",
    "DeploymentName": "gpt-4o-mini"
  }
}
```

## Technical Scenarios

### Scenario 1: Custom REST Endpoint with Agent Framework Agent (Selected)

ASP.NET Core hosts a Microsoft Agent Framework AI agent exposed via a custom REST endpoint that returns A2UI JSON in request/response mode. Optionally co-hosts A2A protocol endpoint for multi-agent scenarios.

**Requirements:**
* Microsoft Agent Framework AI agent (not M365 Agents SDK)
* REST endpoint returning pure A2UI JSON for the rendering service
* Request/response only (no streaming)
* Agent uses LLM + function tools to decide what UI to generate

**Preferred Approach:**
* Custom REST endpoint wrapping `agent.RunAsync()` with A2UI function tools

```text
A2UISampe/
├── Program.cs                    # Host configuration, DI, agent creation, routing
├── Tools/
│   └── A2UITools.cs              # A2UI generation function tools for the agent
├── Services/
│   └── A2UIBuilderService.cs     # A2UI message construction helpers
├── Models/
│   ├── A2UIMessages.cs           # Strongly-typed A2UI message models
│   └── A2UIRequest.cs            # REST endpoint request/response models
├── appsettings.json
└── A2UISampe.csproj
```

```mermaid
graph TB
    subgraph "ASP.NET Core Host"
        subgraph "Agent Framework"
            Agent["AIAgent (ChatClientAgent)"]
            Tools["A2UI Function Tools"]
        end
        subgraph "REST API"
            RestEP["POST /api/a2ui"]
        end
        subgraph "Optional: A2A Protocol"
            A2AEP["MapA2A endpoint"]
        end
        RestEP -->|"RunAsync()"| Agent
        Agent -->|"function call"| Tools
        Tools -->|"A2UI JSON"| Agent
        A2AEP -->|"A2A protocol"| Agent
    end
    
    Renderer[A2UI Rendering Service] -->|"HTTP POST"| RestEP
    RestEP -->|"A2UI JSON array"| Renderer
    OtherAgents[Other Agents] -->|"A2A"| A2AEP
    LLM[Azure OpenAI] <-->|"IChatClient"| Agent
```

**Implementation Details:**

The agent is created using `.AsAIAgent()` on an Azure OpenAI `ChatClient`. A2UI generation is implemented as function tools registered with the agent. When a user asks for a UI, the LLM decides which tool to call and the tool returns A2UI-formatted JSON. The REST endpoint calls `agent.RunAsync()` and returns the result.

```csharp
// Program.cs
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

// Configure Azure OpenAI
string endpoint = builder.Configuration["AzureOpenAI:Endpoint"]!;
string deploymentName = builder.Configuration["AzureOpenAI:DeploymentName"]!;

IChatClient chatClient = new AzureOpenAIClient(
        new Uri(endpoint), new DefaultAzureCredential())
    .GetChatClient(deploymentName)
    .AsIChatClient();

// Create AI Agent with A2UI function tools
AIAgent agent = chatClient.AsAIAgent(
    name: "UIAgent",
    instructions: """
    You are a UI generation agent. When users describe what they need,
    use the available tools to generate appropriate A2UI interface components.
    Always use the tools to generate the UI — do not generate raw JSON yourself.
    """,
    tools: [
        AIFunctionFactory.Create(A2UITools.GenerateForm),
        AIFunctionFactory.Create(A2UITools.GenerateList),
        AIFunctionFactory.Create(A2UITools.GenerateCard)
    ]);

builder.Services.AddSingleton(agent);

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

// REST endpoint for A2UI rendering service
app.MapPost("/api/a2ui", async (A2UIRequest request, AIAgent agent) =>
{
    var response = await agent.RunAsync(request.Prompt);
    // Extract A2UI messages from agent's tool call results
    // or parse from response text
    return Results.Json(response.Text);
});

// Optional: A2A protocol endpoint for multi-agent scenarios
// app.MapA2A(agent, path: "/a2a/ui-agent", agentCard: new()
// {
//     Name = "UI Agent",
//     Description = "Agent that generates A2UI interfaces",
//     Version = "1.0"
// });

app.Run();
```

```csharp
// Tools/A2UITools.cs
using System.ComponentModel;
using Microsoft.Extensions.AI;

public static class A2UITools
{
    [Description("Generate a form UI with input fields and a submit button")]
    public static List<object> GenerateForm(
        [Description("Title of the form")] string title,
        [Description("Comma-separated field names")] string fields,
        [Description("Action name for the submit button")] string submitAction)
    {
        var fieldNames = fields.Split(',', StringSplitOptions.TrimAndRemoveEmptyEntries);
        var components = new List<object>();
        var childIds = new List<string> { "title" };

        components.Add(new { id = "title", component = new { Text = new { text = new { literalString = title }, usageHint = "h2" } } });

        foreach (var field in fieldNames)
        {
            var fieldId = field.Trim().ToLowerInvariant().Replace(" ", "-");
            childIds.Add(fieldId);
            components.Add(new { id = fieldId, component = new { TextField = new {
                label = new { literalString = field.Trim() },
                text = new { path = $"/form/{fieldId}", literalString = "" }
            } } });
        }

        childIds.Add("submit-btn");
        components.Add(new { id = "submit-btn", component = new { Button = new { child = "submit-text", primary = true, action = new { name = submitAction } } } });
        components.Add(new { id = "submit-text", component = new { Text = new { text = new { literalString = "Submit" } } } });
        components.Add(new { id = "root", component = new { Column = new { children = new { explicitList = childIds } } } });

        return new List<object>
        {
            new { surfaceUpdate = new { surfaceId = "main", components } },
            new { dataModelUpdate = new { surfaceId = "main", contents = Array.Empty<object>() } },
            new { beginRendering = new { surfaceId = "main", root = "root" } }
        };
    }

    [Description("Generate a list UI showing items with titles and descriptions")]
    public static List<object> GenerateList(
        [Description("Title of the list")] string title,
        [Description("JSON array of items with 'title' and 'description' properties")] string itemsJson)
    {
        // Parse items and generate list components
        // ... implementation
        return new List<object>();
    }

    [Description("Generate a card UI with title, content, and action buttons")]
    public static List<object> GenerateCard(
        [Description("Card title")] string title,
        [Description("Card body text")] string content,
        [Description("Comma-separated button labels")] string buttons)
    {
        // Generate card components
        // ... implementation
        return new List<object>();
    }
}
```

```csharp
// Models/A2UIRequest.cs
public record A2UIRequest(string Prompt, string? SurfaceId = "main");

public record A2UIActionRequest(
    string SurfaceId,
    string ActionName,
    string SourceComponentId,
    Dictionary<string, object>? Context = null);
```

#### Considered Alternatives

**Option A: A2A protocol hosting (`MapA2A`) with A2UI A2A Extension**

Use the Agent Framework's built-in A2A hosting. The A2UI A2A Extension spec defines how A2UI messages ride inside A2A DataParts with `mimeType: "application/json+a2ui"`. The agent card would advertise A2UI capability via the `extensions` field.

```csharp
app.MapA2A(agent, path: "/a2a/ui-agent", agentCard: new()
{
    Name = "UI Agent", Description = "A2UI generator", Version = "1.0"
});
```

Evaluation: Standards-based, multi-agent interoperable. However, the rendering service would need to speak A2A protocol (JSON-RPC-like messages, task lifecycle). This adds protocol complexity when the consumer just wants A2UI JSON. Also unclear whether the Agent Framework's `MapA2A` exposes A2A extension fields for A2UI advertisement. **Better suited for multi-agent scenarios than direct rendering service consumption.**

**Option B: AG-UI protocol hosting (`MapAGUI`) with A2UI content**

Use the Agent Framework's AG-UI hosting. A2UI explicitly lists AG-UI as a stable transport — "use AG-UI as the pipe, A2UI as the content."

```csharp
builder.Services.AddAGUI();
app.MapAGUI("/", agent);
```

Evaluation: Provides rich streaming, state sync, and tool rendering via CopilotKit. However, AG-UI is **streaming-first** (SSE), which conflicts with the explicit request/response requirement. Also requires CopilotKit on the client side. **Rejected because: streaming-first conflicts with request/response requirement.**

**Option C: Structured output via `RunAsync<T>()`**

Use the agent's structured output capability to have the LLM generate A2UI JSON directly (no function tools).

```csharp
AgentResponse<List<A2UIMessage>> response = await agent.RunAsync<List<A2UIMessage>>("Show booking form");
```

Evaluation: Simpler — no function tools needed. However, LLMs may not reliably generate valid A2UI JSON matching the spec. Function tools provide deterministic, specification-compliant A2UI output while the LLM handles intent classification. **Function tools are more reliable for spec-compliant output.**

### Scenario 2: A2UI JSON Construction Strategy

How to construct A2UI messages in C#.

**Requirements:**
* Conform to A2UI v0.8 specification
* Integrate with Agent Framework function tools
* No dependency on unstable third-party packages

**Preferred Approach:**
* Hand-craft A2UI JSON using anonymous types and `System.Text.Json` serialization, wrapped in Agent Framework function tools

The function tools pattern means A2UI construction happens in deterministic C# code (not LLM generation), ensuring spec compliance. The LLM's role is intent classification — deciding *which* tool to call and with *what parameters*.

**Why not use NuGet packages:**
* `a2ui-net.Core` (0.3.0) — source repo returns 404; cannot verify API; 242 downloads
* `A2UI.Blazor` (0.5.0-preview) — targets v0.9 not v0.8; primarily a renderer; 170 downloads
* Both are preview/unstable with minimal community adoption

### Scenario 3: Request/Response Transport

How to deliver A2UI messages via synchronous HTTP.

**Requirements:**
* Pure HTTP POST request/response
* No streaming, SSE, or WebSocket
* Standard JSON content type
* Rendering service can parse response directly

**Preferred Approach:**
* Custom REST endpoint calling `agent.RunAsync()` and returning JSON array of A2UI messages with `Content-Type: application/json`

```http
POST /api/a2ui HTTP/1.1
Content-Type: application/json

{
  "prompt": "Show me a booking form",
  "surfaceId": "main"
}
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

[
  {"surfaceUpdate": {"surfaceId": "main", "components": [...]}},
  {"dataModelUpdate": {"surfaceId": "main", "contents": [...]}},
  {"beginRendering": {"surfaceId": "main", "root": "root"}}
]
```

For user actions (interactions with the rendered UI):

```http
POST /api/a2ui/action HTTP/1.1
Content-Type: application/json

{
  "surfaceId": "main",
  "action": {
    "name": "submit_booking",
    "sourceComponentId": "submit-btn",
    "context": {"name": "John", "date": "2026-04-15"}
  }
}
```

Response returns updated A2UI messages reflecting the new state.

#### Considered Alternatives

**A2A protocol endpoint (`MapA2A`)**: Request/response is possible with A2A, but the rendering service would need to construct A2A-formatted messages (parts, contextId, etc.) instead of simple JSON. Too much protocol overhead for a REST consumer.

**JSONL (application/x-ndjson)**: More aligned with A2UI's native format. Rejected because: JSON array is more conventional for REST APIs and easier to parse in standard HTTP clients.
