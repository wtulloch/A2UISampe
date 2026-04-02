# A2UI Specification & .NET Integration Deep-Dive Research

**Status:** Complete
**Date:** 2026-04-01
**Scope:** A2UI protocol specification details, .NET integration patterns, and request/response transport

---

## Research Topics & Questions

1. Exact JSON schema for each A2UI message type (surfaceUpdate, dataModelUpdate, beginRendering, deleteSurface)
2. Standard component catalog — available UI components
3. Adjacency list model — how components reference each other
4. Batching multiple messages in a single HTTP response (request/response mode)
5. Complete surfaceUpdate message examples
6. .NET packages: a2ui-net.Core, A2UI.Blazor, a2a-net.Extensions.A2UI
7. C# classes/interfaces for constructing A2UI messages programmatically
8. Request/response transport (non-streaming)

---

## Topic 1: A2UI Protocol Specification (v0.8.2 Stable)

**Source:** https://a2ui.org/specification/v0.8-a2ui/

### Overview

A2UI (Agent-to-User Interface) is an open standard by Google (Apache 2.0) that lets agents send declarative UI descriptions as JSON. The protocol defines:

- **JSONL stream**: Each line is a separate JSON message
- **Four server-to-client message types**: `surfaceUpdate`, `dataModelUpdate`, `beginRendering`, `deleteSurface`
- **Two client-to-server message types**: `userAction`, `error`
- **Adjacency list model**: Flat component lists with ID references (not nested trees)
- **Catalog-based component model**: Components are defined by a separate "Catalog" (standard or custom)

### Core Architecture: Three Decoupled Elements

1. **Component Tree (Structure)**: Defined by `surfaceUpdate` messages
2. **Data Model (State)**: Managed by `dataModelUpdate` messages
3. **Widget Registry (Catalog)**: Client-side mapping of component types to native widgets

### 1.1 Message Type: `surfaceUpdate`

Purpose: Define/update UI component structure within a surface.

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
      },
      {
        "id": "another-component-id",
        "component": {
          "Column": {
            "children": { "explicitList": ["child1", "child2"] }
          }
        }
      }
    ]
  }
}
```

**Schema:**
```
{
  surfaceUpdate: {
    surfaceId: string;        // Required: Target surface
    components: Array<{       // Required: List of components
      id: string;             // Required: Component ID (unique within surface)
      component: {            // Required: Wrapper for component data
        [ComponentType]: {    // Required: Exactly one component type key
          ...properties       // Component-specific properties from catalog
        }
      }
    }>
  }
}
```

Key behaviors:
- Sending a component with an existing `id` **updates** that component (not duplicates)
- Components form an adjacency list (flat structure with ID references)
- Components can be added incrementally (streaming or batched)
- Surfaces are implicitly created on first update

### 1.2 Message Type: `dataModelUpdate`

Purpose: Update the data model that components bind to. Each surface has its own data model.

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

**Schema:**
```
{
  dataModelUpdate: {
    surfaceId: string;      // Required: Target surface
    path?: string;          // Optional: Path within model (e.g., "user"). Root if omitted
    contents: Array<{       // Required: Data entries as adjacency list
      key: string;
      valueString?: string;
      valueNumber?: number;
      valueBoolean?: boolean;
      valueMap?: Array<{...}>;  // Nested map (recursive structure)
    }>
  }
}
```

Key behaviors:
- Data model is **per-surface**
- Uses typed value fields (`valueString`, `valueNumber`, `valueBoolean`, `valueMap`) — LLM-friendly
- Components bound via `path` automatically re-render when data changes
- Granular updates preferred over full replacement

### 1.3 Message Type: `beginRendering`

Purpose: Signal the client to perform the initial render. Prevents "flash of incomplete content."

```json
{
  "beginRendering": {
    "surfaceId": "main",
    "root": "root-component-id",
    "catalogId": "https://a2ui.org/specification/v0_8/standard_catalog_definition.json"
  }
}
```

**Schema:**
```
{
  beginRendering: {
    surfaceId: string;      // Required: Unique surface identifier
    root: string;           // Required: ID of root component
    catalogId?: string;     // Optional: Catalog URL. Defaults to v0.8 standard catalog
    styles?: object;        // Optional: Styling (font, primaryColor)
  }
}
```

Key behaviors:
- **Must come after** the initial `surfaceUpdate` messages for that surface
- Client buffers components and data until this signal
- Each surface can use a different catalog

### 1.4 Message Type: `deleteSurface`

Purpose: Remove a surface and all its components and data.

```json
{
  "deleteSurface": {
    "surfaceId": "modal"
  }
}
```

**Schema:**
```
{
  deleteSurface: {
    surfaceId: string;    // Required: Surface ID to delete
  }
}
```

Key behaviors:
- Removes all components and data for the surface
- Safe to delete non-existent surface (no-op)
- Use when closing modals, dialogs, etc.

---

## Topic 2: Standard Component Catalog (v0.8)

**Source:** https://a2ui.org/specification/v0_8/standard_catalog_definition.json and https://a2ui.org/reference/components/

### Complete Component List

#### Layout Components

| Component | Properties | Required |
|-----------|-----------|----------|
| **Row** | `children` (explicitList/template), `distribution`, `alignment` | children |
| **Column** | `children` (explicitList/template), `distribution`, `alignment` | children |
| **List** | `children` (explicitList/template), `direction`, `alignment` | children |

**Distribution values (Row):** center, end, spaceAround, spaceBetween, spaceEvenly, start
**Distribution values (Column):** start, center, end, spaceBetween, spaceAround, spaceEvenly
**Alignment values:** start, center, end, stretch
**Direction values (List):** vertical, horizontal

#### Display Components

| Component | Properties | Required |
|-----------|-----------|----------|
| **Text** | `text` (BoundValue), `usageHint` | text |
| **Image** | `url` (BoundValue), `altText` (BoundValue), `fit`, `usageHint` | url |
| **Icon** | `name` (BoundValue with enum) | name |
| **Divider** | `axis` | — |
| **Video** | `url` (BoundValue) | url |
| **AudioPlayer** | `url` (BoundValue), `description` (BoundValue) | url |

**Text usageHint:** h1, h2, h3, h4, h5, caption, body
**Image usageHint:** icon, avatar, smallFeature, mediumFeature, largeFeature, header
**Image fit:** contain, cover, fill, none, scale-down
**Icon names (standard set):** accountCircle, add, arrowBack, arrowForward, attachFile, calendarToday, call, camera, check, close, delete, download, edit, event, error, favorite, favoriteOff, folder, help, home, info, locationOn, lock, lockOpen, mail, menu, moreVert, moreHoriz, notificationsOff, notifications, payment, person, phone, photo, print, refresh, search, send, settings, share, shoppingCart, star, starHalf, starOff, upload, visibility, visibilityOff, warning

#### Interactive Components

| Component | Properties | Required |
|-----------|-----------|----------|
| **Button** | `child` (component ID), `primary` (bool), `action` | child, action |
| **TextField** | `label` (BoundValue), `text` (BoundValue), `textFieldType`, `validationRegexp` | label |
| **CheckBox** | `label` (BoundValue), `value` (BoundValue/boolean) | label, value |
| **Slider** | `label` (BoundValue), `value` (BoundValue/number), `minValue`, `maxValue` | value |
| **DateTimeInput** | `value` (BoundValue), `enableDate`, `enableTime` | value |
| **MultipleChoice** | `options` (array), `selections` (BoundValue), `maxAllowedSelections`, `variant`, `filterable` | selections, options |

**TextField types:** date, longText, number, shortText, obscured
**MultipleChoice variants:** checkbox, chips

#### Container Components

| Component | Properties | Required |
|-----------|-----------|----------|
| **Card** | `child` (component ID) | child |
| **Modal** | `entryPointChild` (component ID), `contentChild` (component ID) | both |
| **Tabs** | `tabItems` (array of {title, child}) | tabItems |

### BoundValue Object

Any property that can be data-bound accepts a `BoundValue`:

```json
// Static literal
{ "literalString": "Hello" }

// Data-bound (reactive)
{ "path": "/user/name" }

// Initialization shorthand (sets data model AND binds)
{ "path": "/user/name", "literalString": "Guest" }

// Other literal types
{ "literalNumber": 42 }
{ "literalBoolean": true }
{ "literalArray": ["a", "b"] }
```

### Styles Object (in beginRendering)

```json
{
  "font": "string — primary font",
  "primaryColor": "string — hex code, e.g. '#00BFFF'"
}
```

---

## Topic 3: Adjacency List Model

**Source:** https://a2ui.org/concepts/components/

### How It Works

Components are a **flat list** with ID references instead of nested JSON trees. This is designed for LLM generation — models can generate components piece by piece without worrying about tree nesting.

```
Server sends (flat):              Client builds (tree):
                                  
┌──────────────────────┐          Column (root)
│ root: Column         │          ├── Text: "Welcome"
│   children: [title,  │    →     └── Button
│              button]  │              └── Text: "Go"
│ title: Text          │
│ button: Button       │
│   child: btn_text    │
│ btn_text: Text       │
└──────────────────────┘
```

### Children Specification

Container components define children in two ways:

**Static (`explicitList`)**: Fixed list of child IDs
```json
{ "children": { "explicitList": ["header", "body", "footer"] } }
```

**Dynamic (`template`)**: Generate children from a data-bound array
```json
{
  "children": {
    "template": {
      "dataBinding": "/products",
      "componentId": "product-card-template"
    }
  }
}
```

### Incremental Updates

- **Add**: Send new component definitions with new IDs
- **Update**: Send component definitions with existing ID and new properties
- **Remove**: Update parent's `children` list to exclude removed IDs

---

## Topic 4: Request/Response Transport (Non-Streaming)

**Source:** https://a2ui.org/concepts/transports/ and protocol spec

### Transport Status

| Transport | Status | Notes |
|-----------|--------|-------|
| A2A Protocol | ✅ Stable | Multi-agent systems |
| AG UI | ✅ Stable | Full-stack React |
| **REST API** | 📋 Planned | Simple HTTP endpoints |
| WebSockets | 💡 Proposed | Real-time bidirectional |
| SSE | 💡 Proposed | Web streaming |

### CRITICAL FINDING: REST transport is "Planned" not yet implemented

The A2UI specification is primarily designed for **streaming** via JSONL/SSE. A dedicated REST API transport is listed as "Planned" on the roadmap. However, A2UI is transport-agnostic — "use any method that can send JSON."

### How to Batch for Request/Response

Since A2UI messages are just JSON objects, for non-streaming HTTP responses you can:

1. **Return a JSON array** of A2UI messages in a single HTTP response
2. **Return JSONL** (newline-delimited JSON) in the response body
3. The client parses all messages at once instead of progressively

**Recommended approach for request/response:**

```http
POST /api/agent/chat HTTP/1.1
Content-Type: application/json

{ "message": "Show me restaurants" }
```

**Response as JSON array:**
```http
HTTP/1.1 200 OK
Content-Type: application/json

[
  {"surfaceUpdate": {"surfaceId": "main", "components": [...]}},
  {"dataModelUpdate": {"surfaceId": "main", "contents": [...]}},
  {"beginRendering": {"surfaceId": "main", "root": "root"}}
]
```

**Response as JSONL (application/jsonl or application/x-ndjson):**
```http
HTTP/1.1 200 OK
Content-Type: application/x-ndjson

{"surfaceUpdate": {"surfaceId": "main", "components": [...]}}
{"dataModelUpdate": {"surfaceId": "main", "contents": [...]}}
{"beginRendering": {"surfaceId": "main", "root": "root"}}
```

### Message Ordering Requirements

1. `beginRendering` must come **after** the initial `surfaceUpdate` messages for that surface
2. `surfaceUpdate` can come before or after `dataModelUpdate`
3. Messages for different surfaces are independent

**Recommended batch order:**
```
1. surfaceUpdate   (structure)
2. dataModelUpdate (data)
3. beginRendering   (render signal)
```

### Content-Type Considerations

The spec does not mandate a specific Content-Type for non-streaming. Options:
- `application/json` — for a JSON array of messages
- `application/x-ndjson` or `application/jsonl` — for JSONL format
- `text/event-stream` — for SSE (streaming only)

For **request/response mode**, `application/json` with a JSON array is the most conventional approach for ASP.NET Core.

---

## Topic 5: Complete surfaceUpdate Example

### User Profile Card (from spec)

```json
[
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "root", "component": {"Column": {"children": {"explicitList": ["profile_card"]}}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "profile_card", "component": {"Card": {"child": "card_content"}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "card_content", "component": {"Column": {"children": {"explicitList": ["header_row", "bio_text"]}}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "header_row", "component": {"Row": {"alignment": "center", "children": {"explicitList": ["avatar", "name_column"]}}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "avatar", "component": {"Image": {"url": {"literalString": "https://www.example.com/profile.jpg"}}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "name_column", "component": {"Column": {"alignment": "start", "children": {"explicitList": ["name_text", "handle_text"]}}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "name_text", "component": {"Text": {"usageHint": "h3", "text": {"literalString": "A2A Fan"}}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "handle_text", "component": {"Text": {"text": {"literalString": "@a2a_fan"}}}}]}},
  {"surfaceUpdate": {"surfaceId": "main", "components": [{"id": "bio_text", "component": {"Text": {"text": {"literalString": "Building beautiful apps from a single codebase."}}}}]}},
  {"dataModelUpdate": {"surfaceId": "main", "contents": []}},
  {"beginRendering": {"surfaceId": "main", "root": "root"}}
]
```

### Batched single-response format (all components in one surfaceUpdate)

```json
[
  {
    "surfaceUpdate": {
      "surfaceId": "main",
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
        },
        {
          "id": "buttons",
          "component": {
            "Row": {
              "children": { "explicitList": ["cancel-btn", "ok-btn"] }
            }
          }
        },
        {
          "id": "cancel-btn",
          "component": {
            "Button": {
              "child": "cancel-text",
              "action": { "name": "cancel" }
            }
          }
        },
        {
          "id": "cancel-text",
          "component": {
            "Text": { "text": { "literalString": "Cancel" } }
          }
        },
        {
          "id": "ok-btn",
          "component": {
            "Button": {
              "child": "ok-text",
              "primary": true,
              "action": { "name": "ok" }
            }
          }
        },
        {
          "id": "ok-text",
          "component": {
            "Text": { "text": { "literalString": "OK" } }
          }
        }
      ]
    }
  },
  {
    "dataModelUpdate": {
      "surfaceId": "main",
      "contents": []
    }
  },
  {
    "beginRendering": {
      "surfaceId": "main",
      "root": "root"
    }
  }
]
```

### Form with data binding and actions

```json
[
  {
    "surfaceUpdate": {
      "surfaceId": "booking",
      "components": [
        {
          "id": "root",
          "component": {
            "Column": {
              "children": { "explicitList": ["title", "form-card"] }
            }
          }
        },
        {
          "id": "title",
          "component": {
            "Text": {
              "text": { "literalString": "Book a Table" },
              "usageHint": "h2"
            }
          }
        },
        {
          "id": "form-card",
          "component": {
            "Card": { "child": "form-content" }
          }
        },
        {
          "id": "form-content",
          "component": {
            "Column": {
              "children": { "explicitList": ["name-field", "date-field", "guests-slider", "submit-row"] }
            }
          }
        },
        {
          "id": "name-field",
          "component": {
            "TextField": {
              "label": { "literalString": "Your Name" },
              "text": { "path": "/booking/name", "literalString": "" },
              "textFieldType": "shortText"
            }
          }
        },
        {
          "id": "date-field",
          "component": {
            "DateTimeInput": {
              "value": { "path": "/booking/date" },
              "enableDate": true,
              "enableTime": true
            }
          }
        },
        {
          "id": "guests-slider",
          "component": {
            "Slider": {
              "label": { "literalString": "Number of Guests" },
              "value": { "path": "/booking/guests", "literalNumber": 2 },
              "minValue": 1,
              "maxValue": 20
            }
          }
        },
        {
          "id": "submit-row",
          "component": {
            "Row": {
              "distribution": "end",
              "children": { "explicitList": ["submit-btn"] }
            }
          }
        },
        {
          "id": "submit-btn",
          "component": {
            "Button": {
              "child": "submit-text",
              "primary": true,
              "action": {
                "name": "submit_booking",
                "context": [
                  { "key": "name", "value": { "path": "/booking/name" } },
                  { "key": "date", "value": { "path": "/booking/date" } },
                  { "key": "guests", "value": { "path": "/booking/guests" } }
                ]
              }
            }
          }
        },
        {
          "id": "submit-text",
          "component": {
            "Text": { "text": { "literalString": "Book Now" } }
          }
        }
      ]
    }
  },
  {
    "dataModelUpdate": {
      "surfaceId": "booking",
      "contents": [
        {
          "key": "booking",
          "valueMap": [
            { "key": "name", "valueString": "" },
            { "key": "guests", "valueNumber": 2 }
          ]
        }
      ]
    }
  },
  {
    "beginRendering": {
      "surfaceId": "booking",
      "root": "root"
    }
  }
]
```

---

## Topic 6: .NET A2UI Packages

### Package 1: `a2ui-net.Core` (v0.3.0) by Neuroglia

- **NuGet:** https://www.nuget.org/packages/a2ui-net.Core/0.3.0
- **Source:** https://github.com/neuroglia-io/a2ui (returned 404 — may be private or renamed)
- **License:** Apache-2.0
- **Target:** .NET 10.0
- **Downloads:** 242 total (very new)
- **Description:** "Contains the core abstractions and building blocks of the A2UI Protocol."

**Assessment:** This is a **core models/abstractions** package for A2UI. It likely contains the C# class models for A2UI message types (SurfaceUpdate, DataModelUpdate, etc.) and component definitions. However, the GitHub repo returned 404, so the source code classes cannot be inspected directly. Given it's 343 KB, it contains substantial model definitions.

**FINDING:** The source repo at neuroglia-io/a2ui is not publicly accessible (404). This limits our ability to inspect the exact API surface.

### Package 2: `A2UI.Blazor` (v0.5.0-preview) by 23min

- **NuGet:** https://www.nuget.org/packages/A2UI.Blazor/0.5.0-preview
- **Source:** https://github.com/23min/a2ui-blazor
- **License:** MIT
- **Target:** .NET 10.0
- **Downloads:** 170 total
- **Author:** Peter Bruinsma (23min)

**What it is:** A **Blazor renderer** (client-side) for A2UI — parses JSONL/SSE streams and renders as native Blazor components.

**Two libraries:**
| Package | Purpose |
|---------|---------|
| `A2UI.Blazor` | Client renderer: stream parser, surface manager, component catalog, data binding |
| `A2UI.Blazor.Server` | Server helper: fluent builders, stream writer, ASP.NET Core middleware |

**Protocol compliance:** Targets A2UI v0.9 (which renames v0.8 messages: `beginRendering` → `createSurface`, `surfaceUpdate` → `updateComponents`)

**Key APIs exposed by A2UI.Blazor.Server:**

```csharp
// Registration
builder.Services.AddA2UIServer();
builder.Services.AddA2UIAgent<MyAgent>();
app.UseA2UIAgents();

// Agent interface
public interface IA2UIAgent
{
    string Route { get; }
    Task HandleAsync(A2UIStreamWriter writer, CancellationToken ct);
    Task HandleActionAsync(A2UIStreamWriter writer, UserActionRequest action, CancellationToken ct);
}

// Stream writer
await writer.WriteCreateSurfaceAsync("main");
await writer.WriteUpdateComponentsAsync("main", components);

// Component builder (fluent API)
new ComponentBuilder("root", "Column")
    .Children("greeting")
    .Build();

new ComponentBuilder("greeting", "Text")
    .Text("Hello from A2UI!")
    .UsageHint("h1")
    .Build();
```

**Component catalog (17 standard components):**

| Category | Components |
|----------|-----------|
| Display | Text, Image, Icon, Divider |
| Layout | Row, Column, Card, List, Tabs |
| Input | Button, TextField, CheckBox, ChoicePicker, DateTimeInput, Slider |
| Media | Video, AudioPlayer |

**Custom component registration:**
```csharp
builder.Services.AddA2UIBlazor(registry =>
{
    registry.Register("MyWidget", typeof(MyCustomWidget));
});
```

### Package 3: `a2a-net.Extensions.A2UI` (v0.21.0) by Neuroglia

- **NuGet:** https://www.nuget.org/packages/a2a-net.Extensions.A2UI/0.21.0
- **Source:** https://github.com/neuroglia-io/a2a
- **License:** Apache-2.0
- **Target:** .NET 10.0
- **Downloads:** 672 total

**What it is:** An **A2A protocol extension** that integrates A2UI with the A2A (Agent-to-Agent) protocol. This is part of the larger `a2a-net` ecosystem.

**Key architecture (a2a-net):**
- `A2A.Core` — protocol models
- `A2A.Server` — agent hosting infrastructure
- `IA2AAgentRuntime` — implement agent logic
- Extensions for HTTP, gRPC, JSON-RPC transports
- This package adds A2UI message support to A2A tasks/artifacts

**Usage pattern:**
```csharp
builder.Services.AddA2AServer(server =>
{
    server
        .Host(agent => agent
            .WithCard(card => card
                .WithName("Sample Agent")
                .WithDescription("An example agent"))
            .UseRuntime<ChatAgent>())
        .UseMemoryStore()
        .UseHttpTransport();
});

app.UseA2AServer();
```

---

## Topic 7: Constructing A2UI Messages Programmatically in C#

### Option A: Manual JSON construction (no package dependency)

Since A2UI messages are just JSON, you can construct them with `System.Text.Json`:

```csharp
using System.Text.Json;
using System.Text.Json.Nodes;

// Build a surfaceUpdate
var surfaceUpdate = new JsonObject
{
    ["surfaceUpdate"] = new JsonObject
    {
        ["surfaceId"] = "main",
        ["components"] = new JsonArray
        {
            new JsonObject
            {
                ["id"] = "root",
                ["component"] = new JsonObject
                {
                    ["Column"] = new JsonObject
                    {
                        ["children"] = new JsonObject
                        {
                            ["explicitList"] = new JsonArray("title", "content")
                        }
                    }
                }
            },
            new JsonObject
            {
                ["id"] = "title",
                ["component"] = new JsonObject
                {
                    ["Text"] = new JsonObject
                    {
                        ["text"] = new JsonObject { ["literalString"] = "Hello World" },
                        ["usageHint"] = "h1"
                    }
                }
            }
        }
    }
};

// Build a dataModelUpdate
var dataModelUpdate = new JsonObject
{
    ["dataModelUpdate"] = new JsonObject
    {
        ["surfaceId"] = "main",
        ["contents"] = new JsonArray()
    }
};

// Build beginRendering
var beginRendering = new JsonObject
{
    ["beginRendering"] = new JsonObject
    {
        ["surfaceId"] = "main",
        ["root"] = "root"
    }
};

// Return as JSON array
var batch = new JsonArray(surfaceUpdate, dataModelUpdate, beginRendering);
return Results.Json(batch);
```

### Option B: Use A2UI.Blazor.Server's ComponentBuilder (fluent API)

From the `A2UI.Blazor.Server` package:

```csharp
using A2UI.Blazor.Server;

var components = new List<Dictionary<string, object>>
{
    new ComponentBuilder("root", "Column")
        .Children("title", "card")
        .Build(),
    new ComponentBuilder("title", "Text")
        .Text("Restaurant Finder")
        .UsageHint("h1")
        .Build(),
    new ComponentBuilder("card", "Card")
        .Child("card-content")
        .Build()
};

await writer.WriteUpdateComponentsAsync("main", components);
```

### Option C: Define C# POCO models + serialize

Create strongly-typed models that mirror the A2UI schema:

```csharp
public record A2UIMessage
{
    public SurfaceUpdateMessage? SurfaceUpdate { get; init; }
    public DataModelUpdateMessage? DataModelUpdate { get; init; }
    public BeginRenderingMessage? BeginRendering { get; init; }
    public DeleteSurfaceMessage? DeleteSurface { get; init; }
}

public record SurfaceUpdateMessage
{
    public required string SurfaceId { get; init; }
    public required List<ComponentInstance> Components { get; init; }
}

public record ComponentInstance
{
    public required string Id { get; init; }
    public required Dictionary<string, object> Component { get; init; }
}

public record DataModelUpdateMessage
{
    public required string SurfaceId { get; init; }
    public string? Path { get; init; }
    public required List<DataEntry> Contents { get; init; }
}

public record DataEntry
{
    public required string Key { get; init; }
    public string? ValueString { get; init; }
    public double? ValueNumber { get; init; }
    public bool? ValueBoolean { get; init; }
    public List<DataEntry>? ValueMap { get; init; }
}

public record BeginRenderingMessage
{
    public required string SurfaceId { get; init; }
    public required string Root { get; init; }
    public string? CatalogId { get; init; }
}

public record DeleteSurfaceMessage
{
    public required string SurfaceId { get; init; }
}
```

---

## Topic 8: Request/Response ASP.NET Core Integration

### Minimal API endpoint returning A2UI batch

```csharp
app.MapPost("/api/chat", (ChatRequest request) =>
{
    var messages = new List<object>
    {
        // 1. Surface structure
        new
        {
            surfaceUpdate = new
            {
                surfaceId = "main",
                components = new[]
                {
                    new { id = "root", component = new { Column = new { children = new { explicitList = new[] { "greeting" } } } } },
                    new { id = "greeting", component = new { Text = new { text = new { literalString = "Hello!" }, usageHint = "h1" } } }
                }
            }
        },
        // 2. Data model
        new
        {
            dataModelUpdate = new
            {
                surfaceId = "main",
                contents = Array.Empty<object>()
            }
        },
        // 3. Render signal
        new
        {
            beginRendering = new
            {
                surfaceId = "main",
                root = "root"
            }
        }
    };

    return Results.Json(messages);
});
```

### Content-Type for batch response

For non-streaming request/response:
- **`application/json`** — standard; return a JSON array of A2UI messages
- The client deserializes and processes all messages sequentially

---

## Gaps and Issues Found

### 1. REST Transport Not Yet Specified
The A2UI spec is streaming-first (JSONL/SSE). REST is listed as "Planned." There's no official specification for request/response batching. The approaches above are extrapolated from the protocol's transport-agnostic design.

### 2. `a2ui-net.Core` Source Not Accessible
The Neuroglia `a2ui-net` GitHub repo (https://github.com/neuroglia-io/a2ui) returned HTTP 404. Cannot inspect exact C# classes/interfaces. The package is very new (242 downloads).

### 3. `A2UI.Blazor.Server` Not Published Separately
The `A2UI.Blazor.Server` package with the `ComponentBuilder` and `A2UIStreamWriter` fluent API is mentioned in the README but not listed as a separate NuGet package. It may be source-only or part of `A2UI.Blazor`.

### 4. v0.8 vs v0.9 Message Name Differences
| v0.8 (Stable) | v0.9 (Draft) |
|---------------|-------------|
| `beginRendering` | `createSurface` |
| `surfaceUpdate` | `updateComponents` |
| `dataModelUpdate` | `updateDataModel` |
| `deleteSurface` | `deleteSurface` (same) |

The `A2UI.Blazor` package targets v0.9 names. For v0.8 compatibility, use v0.8 names.

### 5. No Official .NET A2UI Server-Side Generation Library from Google
All .NET packages are community-built. Google's official implementations are Python (ADK) and TypeScript/JavaScript.

### 6. Agent Development Guide is Incomplete
The official guide at https://a2ui.org/guides/agent-development/ ends with "TODO: Continue this guide with examples of how to parse, validate, and send the output to the client renderer without the A2A extension."

---

## References

- A2UI Official Site: https://a2ui.org/
- A2UI v0.8 Protocol Specification: https://a2ui.org/specification/v0.8-a2ui/
- A2UI Standard Catalog JSON Schema: https://a2ui.org/specification/v0_8/standard_catalog_definition.json
- A2UI Component Gallery: https://a2ui.org/reference/components/
- A2UI Message Reference: https://a2ui.org/reference/messages/
- A2UI Transports: https://a2ui.org/concepts/transports/
- A2UI Components & Structure: https://a2ui.org/concepts/components/
- A2UI Data Binding: https://a2ui.org/concepts/data-binding/
- A2UI Agent Development Guide: https://a2ui.org/guides/agent-development/
- A2UI GitHub Repository: https://github.com/google/A2UI
- NuGet a2ui-net.Core: https://www.nuget.org/packages/a2ui-net.Core/0.3.0
- NuGet A2UI.Blazor: https://www.nuget.org/packages/A2UI.Blazor/0.5.0-preview
- NuGet a2a-net.Extensions.A2UI: https://www.nuget.org/packages/a2a-net.Extensions.A2UI/0.21.0
- A2UI.Blazor GitHub: https://github.com/23min/a2ui-blazor
