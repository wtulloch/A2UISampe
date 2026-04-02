# A2UI Protocol Research

## Research Topics & Questions

1. What is the A2UI protocol? What does "A2UI" stand for?
2. Official A2UI protocol specification
3. Protocol schema/format for UI instructions
4. How A2UI works in request/response mode (not streaming)
5. NuGet packages, npm packages, or SDKs related to A2UI
6. Example implementations and code samples
7. Integration with Microsoft Agent Framework / Azure AI Agent Service

## Status: Complete

---

## 1. What is A2UI?

**A2UI stands for "Agent to UI" (Agent-to-User Interface).**

A2UI is an open, declarative UI protocol for agent-driven interfaces. Created by **Google** with contributions from **CopilotKit** and the open-source community. Licensed under **Apache 2.0**.

- **Official Website:** https://a2ui.org/
- **GitHub Repository:** https://github.com/google/A2UI
- **Spec Created:** Sep 19, 2025; Updated: Nov 12, 2025

### Purpose

A2UI solves the problem of how AI agents can safely send rich, interactive UIs across trust boundaries. Instead of text-only responses or risky code execution (e.g., iframes with HTML/JS), A2UI lets agents send **declarative component descriptions** (JSON) that clients render using their own native widgets. It's a universal UI language for AI agents.

### Core Values

1. **Security** — Declarative data, not executable code. Agents can only use pre-approved components from the client's catalog. No UI injection attacks.
2. **LLM-Friendly** — Flat, streaming JSON structure (adjacency list model) designed for easy generation. LLMs can build UIs incrementally.
3. **Framework-Agnostic** — One agent response works everywhere: Angular, Flutter, React, Blazor, SwiftUI, Jetpack Compose, native mobile.
4. **Progressive Rendering** — Streaming UI updates as they're generated; users see the interface building in real-time.

### What A2UI Is NOT

- Not a framework (it's a protocol)
- Not a replacement for HTML (for agent-generated UIs, not static sites)
- Not a robust styling system (client controls styling)
- Not limited to web (works on mobile and desktop)

---

## 2. Official A2UI Protocol Specification

### Specification Versions

| Version | Status | Description |
|---------|--------|-------------|
| **v0.8** | **Stable** | Current production release. Surfaces, components, data binding, adjacency list model. |
| **v0.9** | Draft | Adds `createSurface`, client-side functions, custom catalogs, and the extension specification. |

- v0.8 Spec: https://a2ui.org/specification/v0.8-a2ui/
- v0.9 Spec: https://a2ui.org/specification/v0.9-a2ui/
- Evolution Guide v0.8→v0.9: https://a2ui.org/specification/v0.9-evolution-guide/
- A2A Extension: https://a2ui.org/specification/v0.8-a2a-extension/

### Core Architecture — Three Decoupled Layers

1. **Component Tree (Structure)** — Server-provided tree of abstract components describing UI structure via `surfaceUpdate` messages
2. **Data Model (State)** — Server-provided JSON object containing dynamic values via `dataModelUpdate` messages
3. **Widget Registry (Catalog)** — Client-defined mapping of component types to native widget implementations

---

## 3. Protocol Schema / Message Format

### Communication Format

All UI descriptions are transmitted as **JSON Lines (JSONL)**. Each line is a separate JSON object representing a single message. Typically transported over **Server-Sent Events (SSE)**.

### Server-to-Client Message Types (v0.8)

#### 3.1 `surfaceUpdate` — Define or update UI components

```json
{
  "surfaceUpdate": {
    "surfaceId": "main_content_area",
    "components": [
      {
        "id": "unique-component-id",
        "component": {
          "Text": {
            "text": { "literalString": "Hello, World!" }
          }
        }
      }
    ]
  }
}
```

#### 3.2 `dataModelUpdate` — Update application state

```json
{
  "dataModelUpdate": {
    "surfaceId": "main_content_area",
    "path": "user",
    "contents": [
      { "key": "name", "valueString": "Bob" },
      { "key": "isVerified", "valueBoolean": true },
      {
        "key": "address",
        "valueMap": [
          { "key": "street", "valueString": "123 Main St" },
          { "key": "city", "valueString": "Anytown" }
        ]
      }
    ]
  }
}
```

Typed value fields: `valueString`, `valueNumber`, `valueBoolean`, `valueMap`.

#### 3.3 `beginRendering` — Signal the client to render

```json
{
  "beginRendering": {
    "surfaceId": "main",
    "root": "root-component",
    "catalogId": "https://a2ui.org/specification/v0_8/standard_catalog_definition.json",
    "styles": {}
  }
}
```

Must be sent AFTER `surfaceUpdate` messages. Prevents "flash of incomplete content."

#### 3.4 `deleteSurface` — Remove a surface

```json
{
  "deleteSurface": {
    "surfaceId": "modal"
  }
}
```

### Client-to-Server Message Types

#### `userAction` — Report user interaction

```json
{
  "userAction": {
    "name": "submit_form",
    "surfaceId": "main_content_area",
    "sourceComponentId": "submit_btn",
    "timestamp": "2025-09-19T17:05:00Z",
    "context": {
      "userInput": "User input text",
      "formId": "f-123"
    }
  }
}
```

#### `error` — Report client-side error

Flexible structure for any relevant error information.

### Adjacency List Model

UI is defined as a **flat list of components**. Tree structure is built via ID references. Container components (Row, Column, List, Card) reference children by ID:

```json
{
  "surfaceUpdate": {
    "components": [
      {
        "id": "root",
        "component": {
          "Column": {
            "children": { "explicitList": ["greeting", "buttons"] }
          }
        }
      },
      {
        "id": "greeting",
        "component": {
          "Text": { "text": { "literalString": "Hello" } }
        }
      }
    ]
  }
}
```

### Data Binding — BoundValue Object

Properties can be literal or data-bound:
- Literal only: `"text": { "literalString": "Hello" }`
- Path only (dynamic): `"text": { "path": "/user/name" }`
- Both (initialization shorthand): `"text": { "path": "/user/name", "literalString": "Guest" }`

### Children Types

- **`explicitList`** — Static, known list of child component IDs
- **`template`** — Render dynamic list from data-bound array (with `dataBinding` path and `componentId`)

### Standard Catalog Components

Text, Button, Card, Row, Column, TextField, CheckBox, DateTimeInput, Slider, MultipleChoice, List, Tabs, Modal, Image, Icon, Video, AudioPlayer, Divider, and more.

### JSON Schemas

- Server-to-client envelope: https://a2ui.org/specification/v0_8/server_to_client.json
- Standard catalog definition: https://a2ui.org/specification/v0_8/standard_catalog_definition.json
- Client-to-server: referenced in Section 8 of the v0.8 spec
- Resolved schema (with standard catalog): `server_to_client_with_standard_catalog.json`

### Catalog Negotiation

1. **Server advertises capabilities** in Agent Card (`supportedCatalogIds`, `acceptsInlineCatalogs`)
2. **Client declares supported catalogs** in every message via `a2uiClientCapabilities` metadata
3. **Server chooses catalog** in the `beginRendering` message via `catalogId` field

---

## 4. Request/Response Mode (Non-Streaming)

### Transport-Agnostic Design

A2UI is explicitly **transport-agnostic**. While streaming (JSONL/SSE) is the primary design, the protocol works over:

| Transport | Status | Use Case |
|-----------|--------|----------|
| **A2A Protocol** | ✅ Stable | Multi-agent systems, enterprise meshes |
| **AG UI** | ✅ Stable | Full-stack React applications |
| **REST / HTTP** | 📋 Planned | Simple request-response |
| **WebSockets** | 💡 Proposed | Real-time bidirectional |
| **SSE** | 💡 Proposed | Web streaming |

### How Request/Response Works

For non-streaming (request/response) mode, the same JSON messages are applicable — they are just delivered as a batch (array or JSONL block) rather than streamed. The protocol specifies messages as individual JSON objects; they can be collected and sent together.

**Recommended message order:**

```
{ "surfaceUpdate":    { "surfaceId": "main", "components": [...] } }
{ "dataModelUpdate":  { "surfaceId": "main", "contents": {...} } }
{ "beginRendering":   { "surfaceId": "main", "root": "root-id" } }
```

The client buffers all messages and only renders when `beginRendering` is received. This makes request/response mode straightforward:

1. Server generates all messages
2. Returns them as a batch (JSON array or JSONL block)
3. Client processes each message sequentially
4. Client renders after `beginRendering` signal

**User actions** are sent via A2A message (or POST request) from client to server. The server responds with new `surfaceUpdate` / `dataModelUpdate` messages.

### Data Flow (Request/Response)

```
Client → POST (user prompt) → Agent Server
Agent Server → (generates UI) → Returns JSONL batch
  { surfaceUpdate: ... }
  { dataModelUpdate: ... }
  { beginRendering: ... }
Client → Parse batch → Build component tree → Render
User → Interaction → POST (userAction) → Agent Server
Agent Server → Returns UI update batch
```

---

## 5. Available SDKs and Packages

### Official / Maintained Renderers (by Google/A2UI team)

| Platform | npm Package | Status |
|----------|-------------|--------|
| **React** (Web) | `@a2ui/react` | ✅ Stable v0.8 |
| **Lit** (Web Components) | `@a2ui/lit` (120K+ downloads) | ✅ Stable v0.8+v0.9 |
| **Angular** | `@a2ui/angular` | ✅ Stable v0.8+v0.9 |
| **Flutter** (GenUI SDK) | (Dart package) | ✅ Stable v0.8+v0.9 |
| **SwiftUI** | — | 🚧 Planned Q2 |
| **Jetpack Compose** | — | 🚧 Planned Q2 |

### npm Packages (79 packages on npm)

| Package | Description | Downloads |
|---------|-------------|-----------|
| `@a2ui/lit` | Official Lit renderer | 120,627 |
| `@copilotkit/a2ui-renderer` | CopilotKit's A2UI React renderer | 100,078 |
| `@a2ui/web_core` | A2UI Core Library | 93,584 |
| `@a2ui-sdk/react` | Community React SDK (shadcn/ui + Tailwind) | 3,903 |
| `@a2ui-sdk/types` | TypeScript types for A2UI protocol | 3,879 |
| `@a2ui-sdk/utils` | Utility functions for A2UI protocol | 3,831 |
| `@a2ui/react` | Official React renderer | 3,119 |
| `@a2ui/angular` | Official Angular renderer | 1,405 |
| `a2ui-vue` | Vue 3 renderer | 572 |
| `@alis-build/a2ui-vuetify-renderer` | Vuetify renderer | 677 |

### NuGet Packages (.NET)

| Package | Description | Version |
|---------|-------------|---------|
| **`A2UI.Blazor`** | A2UI renderer for Blazor WebAssembly | 0.5.0-preview (.NET 10) |
| **`a2ui-net.Core`** | Core abstractions/building blocks of A2UI Protocol | 0.3.0 (.NET 10) |
| **`a2a-net.Extensions.A2UI`** | A2UI extension for A2A-net | 0.21.0 (.NET 10) |

### Community Implementations

| Project | Platform | Stars |
|---------|----------|-------|
| `shawnwang15/a2ui-vue` | Vue 3 | 105 |
| `xuzeyu91/A2UI.Blazor` | .NET Blazor (C#) | 30 |
| `easyops-cn/a2ui-sdk` | React/TypeScript SDK | 28 |
| `lmee/A2UI-Android` | Jetpack Compose | 27 |
| `southleft/a2ui-bridge` | Framework adapters | 21 |
| `vishalmysore/simplea2ui` | A2A+A2UI client | 13 |
| `tanaikech/A2UI-for-Google-Apps-Script` | Google Apps Script | 10 |
| `actioncard/a2ui-elixir` | Elixir/Phoenix | 5 |

---

## 6. Example Code — .NET Blazor Implementation

### A2UI.Blazor Project Structure (from xuzeyu91/A2UI.Blazor)

```
src/
├── A2UI.Core/                    # Core protocol processing library
├── A2UI.Blazor.Components/       # Blazor component library  
├── A2UI.AgentSDK/                # Agent-side SDK
└── A2UI.Theming/                 # Theme system
```

NuGet packages provided (not yet published to nuget.org as release):
- `A2UI.Core` — Core protocol library
- `A2UI.Blazor` — Blazor component library
- `A2UI.AgentSDK` — Agent development SDK
- `A2UI.Theming` — Theme system

### Blazor Server Setup (C#)

```csharp
using A2UI.Core.Processing;
using A2UI.Theming;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register A2UI services
builder.Services.AddScoped<MessageProcessor>();
builder.Services.AddScoped<DataBindingResolver>(sp => 
    new DataBindingResolver(sp.GetRequiredService<MessageProcessor>()));
builder.Services.AddScoped<EventDispatcher>();
builder.Services.AddSingleton<ThemeService>();

var app = builder.Build();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.Run();
```

### Using SurfaceBuilder (Agent SDK)

```csharp
using A2UI.AgentSDK;
using A2UI.AgentSDK.Builders;

var messages = new SurfaceBuilder("form-surface")
    .AddColumn("root", col => col
        .AddChild("title")
        .AddChild("name-field")
        .AddChild("submit-btn"))
    .AddText("title", text => text
        .WithText("User Registration")
        .WithUsageHint(A2UIConstants.TextUsageHints.H2))
    .AddTextField("name-field", field => field
        .WithPlaceholder("Enter name")
        .WithValue("$.name"))
    .AddButton("submit-btn", btn => btn
        .WithChild("submit-text")
        .WithAction("submit_form")
        .AsPrimary())
    .AddText("submit-text", text => text
        .WithText("Submit"))
    .WithRoot("root")
    .Build();
```

### React SDK Usage (TypeScript)

```tsx
import {
  A2UIProvider,
  A2UIRenderer,
  useA2UIMessageHandler,
  type A2UIMessage,
  type A2UIAction,
} from '@a2ui-sdk/react/0.8'

function App() {
  return (
    <A2UIProvider>
      <MyApp />
    </A2UIProvider>
  )
}

function MyApp() {
  const { processMessage } = useA2UIMessageHandler()

  useEffect(() => {
    const message: A2UIMessage = { /* A2UI message from backend */ }
    processMessage(message)
  }, [processMessage])

  const handleAction = (action: A2UIAction) => {
    console.log('Action received:', action)
  }

  return <A2UIRenderer onAction={handleAction} />
}
```

### Complete JSONL Stream Example (Profile Card)

```jsonl
{"surfaceUpdate": {"components": [{"id": "root", "component": {"Column": {"children": {"explicitList": ["profile_card"]}}}}]}}
{"surfaceUpdate": {"components": [{"id": "profile_card", "component": {"Card": {"child": "card_content"}}}]}}
{"surfaceUpdate": {"components": [{"id": "card_content", "component": {"Column": {"children": {"explicitList": ["header_row", "bio_text"]}}}}]}}
{"surfaceUpdate": {"components": [{"id": "header_row", "component": {"Row": {"alignment": "center", "children": {"explicitList": ["avatar", "name_column"]}}}}]}}
{"surfaceUpdate": {"components": [{"id": "avatar", "component": {"Image": {"url": {"literalString": "https://www.example.com/profile.jpg"}}}}]}}
{"surfaceUpdate": {"components": [{"id": "name_column", "component": {"Column": {"alignment": "start", "children": {"explicitList": ["name_text", "handle_text"]}}}}]}}
{"surfaceUpdate": {"components": [{"id": "name_text", "component": {"Text": {"usageHint": "h3", "text": {"literalString": "A2A Fan"}}}}]}}
{"surfaceUpdate": {"components": [{"id": "handle_text", "component": {"Text": {"text": {"literalString": "@a2a_fan"}}}}]}}
{"surfaceUpdate": {"components": [{"id": "bio_text", "component": {"Text": {"text": {"literalString": "Building beautiful apps."}}}}]}}
{"dataModelUpdate": {"contents": {}}}
{"beginRendering": {"root": "root"}}
```

---

## 7. Integration with Microsoft Agent Framework / Azure AI Agent Service

### Direct Integration Status

**No direct Microsoft-specific A2UI integration was found.** A2UI is a Google-created protocol. There is no `microsoft/a2ui` repository (returns 404), and Microsoft Learn documentation does not reference A2UI as a first-party feature.

### Indirect Integration Paths

A2UI is designed to be framework-and-agent-agnostic. Integration with Microsoft Agent Framework is possible through:

1. **Transport Agnosticism** — A2UI messages are just JSON. Any agent (including Azure AI agents) can produce A2UI JSON as structured output.
2. **A2A Protocol** — A2UI has an A2A (Agent-to-Agent) extension. Since Microsoft is also adopting A2A, agents built with Microsoft frameworks could exchange A2UI messages via A2A.
3. **REST/HTTP** — Any .NET API (including Azure Functions, ASP.NET Core) can serve A2UI messages. The agent simply returns JSONL as the response body.
4. **.NET NuGet packages** — `a2ui-net.Core` (v0.3.0) and `a2a-net.Extensions.A2UI` (v0.21.0) provide .NET abstractions to work with the A2UI protocol.
5. **The workspace project** (`A2UISampe`) appears to be a .NET 10 ASP.NET Core project that could serve A2UI messages from an API endpoint.

### How an Azure AI Agent Could Use A2UI

1. Agent receives user prompt
2. Agent processes with LLM (Gemini, GPT, Claude, etc.)
3. Agent generates A2UI JSON messages as structured output (tool call or direct generation)
4. Agent returns messages to client via HTTP response
5. Client-side renderer (Blazor, React, etc.) parses and renders native UI

---

## 8. Key Concepts Summary

| Concept | Description |
|---------|-------------|
| **Surface** | A contiguous region of screen (dialog, sidebar, main view) identified by `surfaceId` |
| **Component** | UI element (Button, TextField, Card, etc.) with unique `id` |
| **Data Model** | Per-surface JSON state; components bind to it via paths |
| **Catalog** | Set of available component types + their schemas |
| **BoundValue** | Object that is either literal (`literalString`) or data-bound (`path`) |
| **Adjacency List** | Flat list of components with ID references for parent-child relationships |
| **JSONL** | Each message is a single JSON object on one line |

---

## 9. References

- Official Spec (v0.8): https://a2ui.org/specification/v0.8-a2ui/
- Official Spec (v0.9): https://a2ui.org/specification/v0.9-a2ui/
- GitHub: https://github.com/google/A2UI
- Introduction: https://a2ui.org/introduction/what-is-a2ui/
- Message Reference: https://a2ui.org/reference/messages/
- Component Gallery: https://a2ui.org/reference/components/
- Renderers: https://a2ui.org/reference/renderers/
- Agents (Server-side): https://a2ui.org/reference/agents/
- Transports: https://a2ui.org/concepts/transports/
- Ecosystem Comparison: https://a2ui.org/introduction/agent-ui-ecosystem/
- A2UI.Blazor (.NET): https://github.com/xuzeyu91/A2UI.Blazor
- A2UI SDK (React/TS): https://github.com/easyops-cn/a2ui-sdk
- NuGet `a2ui-net.Core`: https://www.nuget.org/packages/a2ui-net.Core
- NuGet `A2UI.Blazor`: https://www.nuget.org/packages/A2UI.Blazor/0.5.0-preview
- npm `@a2ui/lit`: https://www.npmjs.com/package/@a2ui/lit
- npm `@copilotkit/a2ui-renderer`: https://www.npmjs.com/package/@copilotkit/a2ui-renderer
- Sample Agents: https://github.com/google/A2UI/tree/main/samples/agent/adk

---

## 10. Clarifying Questions / Gaps

1. **REST transport not yet documented** — The v0.8 spec primarily describes SSE/streaming. "REST API" transport is listed as "📋 Planned." For non-streaming request/response, the protocol messages work the same way (batch delivery) but formal documentation/examples for pure REST endpoints are still pending from the A2UI team.
2. **No official Microsoft integration** — A2UI is a Google-led protocol. No Microsoft Learn docs or first-party Azure SDK support exists. Integration requires using community NuGet packages (`a2ui-net.Core`, `A2UI.Blazor`) or hand-crafting JSON.
3. **NuGet packages are pre-release** — `A2UI.Blazor` is at 0.5.0-preview, `a2ui-net.Core` is at 0.3.0. These are early-stage, community-maintained packages.
4. **v0.9 is unstable** — The draft spec has "changed significantly recently and may continue to evolve." Recommendation is to use v0.8 for production.
5. **Client-to-server schema** — The complete client-to-server JSON Schema is referenced but included via `{% include %}` in the spec (not directly inline). It should be accessible from the GitHub repo's JSON files.
