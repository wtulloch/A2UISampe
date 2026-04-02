# Microsoft Agent Framework SDK for .NET — Research

## Research Topics & Questions

1. Official Microsoft Agent Framework SDK — NuGet packages, GitHub repo
2. How to create agents using Microsoft.Agents.* packages in .NET
3. Agent request/response model (non-streaming)
4. How agents process messages and return structured responses
5. Integration patterns — returning structured JSON (A2UI format) from agents
6. Channel/activity model and custom payload support
7. Relationship between Microsoft Agent Framework and Azure AI Foundry / Bot Framework
8. Examples of integrating with third-party UI protocols
9. Microsoft.Agents NuGet packages and versions
10. Microsoft.Agents.Builder, Microsoft.Agents.Hosting.AspNetCore packages
11. IAgentActivityHandler or equivalent interface
12. ASP.NET Core endpoint configuration

---

## 1. SDK Identity & Naming

The SDK is officially called **Microsoft 365 Agents SDK** (formerly tied to Bot Framework). It is a comprehensive framework for building enterprise-grade agents deployable to M365 Copilot, Microsoft Teams, WebChat, and custom apps.

- **Umbrella repo**: https://github.com/microsoft/agents (samples, specs, cross-language)
- **.NET SDK repo**: https://github.com/microsoft/agents-for-net (source code, GA status)
- **Official docs**: https://learn.microsoft.com/en-us/microsoft-365/agents-sdk/
- **.NET API Reference**: https://learn.microsoft.com/en-us/dotnet/api/?view=m365-agents-sdk
- **Project state**: Generally Available (GA), latest release v1.4 (.NET)

NOTE: There is a separate **Microsoft Agent Framework** project (https://github.com/microsoft/agent-framework) which is a different layer focused on AI orchestration (using `Microsoft.Agents.AI.*` packages). The two work together — M365 Agents SDK provides **hosting, channels, and activity protocol**; Agent Framework provides **AI orchestration**.

---

## 2. NuGet Packages & Versions

### Core M365 Agents SDK Packages (GA line — publisher: `nugetbotbuilder`)

All `1.4.*` stable, `1.5.90-beta` nightly:

| Package | Description | Latest Stable |
|---|---|---|
| `Microsoft.Agents.Hosting.AspNetCore` | ASP.NET Core hosting integration (**.NET 8.0+ required**) | 1.4.* |
| `Microsoft.Agents.Builder` | `AgentApplication`, `ITurnContext`, routing, state | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.Core` | Core models: `IActivity`, `Activity`, `MessageFactory`, `Attachment`, `ChannelAccount` | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.Storage` | `IStorage` interface, `MemoryStorage` | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.Authentication` | Token validation | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.Authentication.Msal` | MSAL-based auth tokens | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.Connector` | ConnectorClient, UserTokenClient | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.Storage.Transcript` | Transcript logging | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.Extensions.Teams` | Teams-specific extensions | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.CopilotStudio.Client` | Copilot Studio integration | 1.4.* / 1.5.90-beta |
| `Microsoft.Agents.M365Copilot.Core` | M365 Copilot client | 1.1.0 |

### Agent Framework (AI Orchestration) Packages (publisher: `MicrosoftAgentFramework`)

Pre-release, version `1.0.0-rc5`:

| Package | Description | Latest |
|---|---|---|
| `Microsoft.Agents.AI.Abstractions` | Interfaces for AI agent abstraction | 1.0.0-rc5 |
| `Microsoft.Agents.AI` | Core AI agent functionality | 1.0.0-rc5 |
| `Microsoft.Agents.AI.OpenAI` | OpenAI integration | 1.0.0-rc5 |
| `Microsoft.Agents.AI.AzureAI` | Azure AI / Foundry Agents integration | 1.0.0-rc5 |
| `Microsoft.Agents.AI.Workflows` | Workflow support | 1.0.0-rc5 |
| `Microsoft.Agents.AI.Hosting` | Hosting for AI agents | 1.0.0-preview.260330.1 |

### Minimum Packages for a Basic Agent

```xml
<PackageReference Include="Microsoft.Agents.Hosting.AspNetCore" Version="1.4.*" />
<PackageReference Include="Microsoft.Agents.Authentication.Msal" Version="1.4.*" />
```

The `Microsoft.Agents.Hosting.AspNetCore` package pulls in:
- `Microsoft.Agents.Builder` (AgentApplication, ITurnContext, etc.)
- `Microsoft.Agents.Core` (IActivity, Activity, MessageFactory, etc.)
- `Microsoft.Agents.Storage` (IStorage)

---

## 3. Agent Architecture & Activity Model

### Core Concepts

The SDK is built on the **Activity Protocol** — a standardized communication format inherited from Bot Framework:

- **Activity**: The fundamental unit of communication (`IActivity` / `Activity` class in `Microsoft.Agents.Core.Models`)
- **Turn**: A single request-response cycle. Agent receives an Activity, processes it, and sends reply Activities.
- **TurnContext** (`ITurnContext`): Provides the context for a turn — incoming activity, adapter, response methods.
- **TurnState** (`ITurnState`): Per-turn state container.

### IActivity Key Properties (for structured responses)

| Property | Type | Purpose |
|---|---|---|
| `Type` | string | Activity type: `message`, `event`, `invoke`, `conversationUpdate`, etc. |
| `Text` | string | Text content (plain, Markdown, or XML — controlled by `TextFormat`) |
| `Value` | object | **Programmatic payload** — arbitrary structured data (key for A2UI!) |
| `ValueType` | string | Identifies the shape/schema of `Value` |
| `Attachments` | `IList<Attachment>` | Structured content cards (Adaptive Cards, etc.) |
| `ChannelData` | object | Channel-specific extensibility data |
| `Entities` | `IList<Entity>` | Metadata objects (not user-visible content) |
| `Name` | string | Controls meaning of event activities + schema of Value |
| `DeliveryMode` | string | `normal`, `notification`, `expectReplies` |
| `Properties` | IDictionary | Additional custom properties (serialized to JSON) |

### Attachment Model

```csharp
new Attachment
{
    ContentType = "application/vnd.a2ui+json",  // custom MIME type
    Content = myA2UIPayloadObject,               // any .NET object, serialized to JSON
    Name = "ui-instructions"                     // optional label
}
```

The `Attachment.Content` property accepts any `object` and serializes it to JSON in the wire format. The `ContentType` field is a MIME-type string that tells the receiver how to interpret it.

---

## 4. Creating an Agent in ASP.NET Core

### Step-by-step Setup

**1. Create a web project:**
```bash
dotnet new web
dotnet add package Microsoft.Agents.Hosting.AspNetCore
```

**2. Program.cs setup:**
```csharp
using Microsoft.Agents.Builder;
using Microsoft.Agents.Builder.App;
using Microsoft.Agents.Builder.State;
using Microsoft.Agents.Core.Models;
using Microsoft.Agents.Hosting.AspNetCore;
using Microsoft.Agents.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();
builder.AddAgentApplicationOptions();      // loads "AgentApplication" config section
builder.AddAgent<MyAgent>();               // registers agent as transient
builder.Services.AddSingleton<IStorage, MemoryStorage>();

// Auth (optional for dev)
builder.Services.AddControllers();
builder.Services.AddAgentAspNetAuthentication(builder.Configuration);

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapAgentRootEndpoint();                // GET "/"
app.MapAgentApplicationEndpoints(requireAuth: !app.Environment.IsDevelopment());

if (app.Environment.IsDevelopment())
    app.Urls.Add("http://localhost:3978");

app.Run();
```

**3. Agent class (inheriting AgentApplication):**
```csharp
public class MyAgent : AgentApplication
{
    public MyAgent(AgentApplicationOptions options) : base(options)
    {
        OnConversationUpdate(ConversationUpdateEvents.MembersAdded, WelcomeAsync);
        OnActivity(ActivityTypes.Message, OnMessageAsync, rank: RouteRank.Last);
    }

    private async Task WelcomeAsync(ITurnContext ctx, ITurnState state, CancellationToken ct)
    {
        foreach (var m in ctx.Activity.MembersAdded)
            if (m.Id != ctx.Activity.Recipient.Id)
                await ctx.SendActivityAsync(MessageFactory.Text("Welcome!"), ct);
    }

    private async Task OnMessageAsync(ITurnContext ctx, ITurnState state, CancellationToken ct)
    {
        await ctx.SendActivityAsync($"You said: {ctx.Activity.Text}", cancellationToken: ct);
    }
}
```

### Key Extension Methods

| Method | Purpose |
|---|---|
| `builder.AddAgentApplicationOptions()` | Loads config from `appsettings.json` "AgentApplication" section |
| `builder.AddAgent<T>()` | Registers `T : AgentApplication` as transient |
| `app.MapAgentRootEndpoint()` | Maps `GET /` health check |
| `app.MapAgentApplicationEndpoints()` | Maps `POST /api/messages` for agent message processing |
| `builder.Services.AddAgentAspNetAuthentication()` | Configures JWT validation for Azure Bot Service / Entra |

### Default Endpoint

The agent listens on `POST /api/messages` by default (configurable).

### appsettings.json (anonymous/dev mode)

```json
{
  "TokenValidation": {
    "Enabled": false
  }
}
```

---

## 5. Returning Structured Responses (A2UI Integration Pattern)

The SDK provides **multiple mechanisms** to include structured JSON data in agent responses, all usable for A2UI payloads:

### Option A: Activity.Value — Programmatic Payload (Recommended for A2UI)

The `Value` property on `IActivity` is designed for **programmatic payloads** that aren't meant for direct text display. Combined with `ValueType` to identify the schema:

```csharp
private async Task OnMessageAsync(ITurnContext ctx, ITurnState state, CancellationToken ct)
{
    var a2uiPayload = new
    {
        version = "1.0",
        instructions = new[] {
            new { type = "textBlock", text = "Hello from agent" },
            new { type = "button", label = "Click me", action = "submit" }
        }
    };

    var reply = ctx.Activity.CreateReply();
    reply.Type = ActivityTypes.Message;
    reply.Text = "Here are your UI instructions";       // fallback text
    reply.Value = a2uiPayload;                          // structured A2UI data
    reply.ValueType = "application/vnd.a2ui+json";      // identifies the schema
    await ctx.SendActivityAsync(reply, ct);
}
```

### Option B: Attachments with Custom ContentType

For richer content, use `Attachment` with a custom MIME type:

```csharp
var reply = MessageFactory.Attachment(new Attachment
{
    ContentType = "application/vnd.a2ui+json",
    Content = a2uiPayload,
    Name = "a2ui-instructions"
});
await ctx.SendActivityAsync(reply, ct);
```

### Option C: ChannelData for Channel-Specific Extensions

The `ChannelData` property provides extensibility per-channel:

```csharp
var reply = ctx.Activity.CreateReply();
reply.ChannelData = new { a2ui = a2uiPayload };
await ctx.SendActivityAsync(reply, ct);
```

### Option D: Entities for Metadata

The `Entities` list carries metadata. Less appropriate for primary UI payloads but usable for supplemental A2UI data.

### Option E: Custom Activity Type

You can define a custom activity type (e.g., `a2ui.instruction`) if building a fully custom channel:

```csharp
var activity = new Activity
{
    Type = "a2ui.instruction",
    Value = a2uiPayload,
    ValueType = "application/vnd.a2ui+json"
};
await ctx.SendActivityAsync(activity, ct);
```

### Recommendation for A2UI

**Use `Value` + `ValueType` on a message activity** (Option A). This is the most idiomatic pattern because:
- `Value` is explicitly designed for programmatic payloads
- `ValueType` provides schema identification
- `Text` can serve as a fallback for clients that don't understand A2UI
- No custom MIME type registration required on channels
- The receiving client inspects `ValueType` to decide whether to render A2UI vs plain text

---

## 6. Request/Response Model (Non-Streaming)

### Turn Lifecycle

1. **Client sends** an HTTP POST to `/api/messages` with an Activity JSON body
2. **IAgentHttpAdapter.ProcessAsync** deserializes the incoming Activity
3. The **AgentApplication** routes the Activity based on type/content to registered handlers
4. Handler methods receive `ITurnContext` + `ITurnState` + `CancellationToken`
5. Handler calls `ctx.SendActivityAsync(...)` one or more times — each call sends a reply Activity back
6. Turn completes, state is persisted

### Key: Non-streaming send

```csharp
// Send a single activity
ResourceResponse response = await ctx.SendActivityAsync(replyActivity, ct);

// Send multiple activities at once
ResourceResponse[] responses = await ctx.SendActivitiesAsync(new IActivity[] { a1, a2 }, ct);
```

### DeliveryMode: expectReplies

For synchronous request-response (no proactive messaging), set `DeliveryMode = "expectReplies"` on the incoming activity. Replies are batched and returned in the HTTP response body rather than via callback URL.

---

## 7. Relationship to Bot Framework and Azure AI Foundry

### Evolution Path

```
Bot Framework v4 → Microsoft 365 Agents SDK (M365 Agents SDK)
```

- The M365 Agents SDK is the **successor** to Bot Framework v4
- Same underlying Activity Protocol, same channel model
- Packages migrated from `Microsoft.Bot.*` → `Microsoft.Agents.*`
- The `AgentApplication` class replaces `ActivityHandler` from Bot Framework
- Azure Bot Service remains the channel registration/management layer

### Azure AI Foundry (formerly Azure AI)

- The **Agent Framework** (`Microsoft.Agents.AI.*`) is a **separate orchestration layer** that can be used with the M365 Agents SDK
- Azure AI Foundry provides AI services (LLMs, retrieval, reasoning)
- Semantic Kernel is another orchestration option
- The M365 Agents SDK is **AI-agnostic** — you can use any AI provider

### Two-Layer Architecture

```
┌──────────────────────────────────────┐
│  Your Agent Code                     │
│  (AgentApplication subclass)         │
├──────────────────────────────────────┤
│  AI Orchestration Layer (OPTIONAL)   │
│  - Agent Framework (Microsoft.Agents.AI.*)│
│  - Semantic Kernel                   │
│  - Custom AI integration            │
├──────────────────────────────────────┤
│  M365 Agents SDK                     │
│  - Hosting (ASP.NET Core)            │
│  - Activity Protocol / Channel Model │
│  - Authentication                    │
│  - State Management                 │
├──────────────────────────────────────┤
│  Channels                            │
│  - Teams, M365 Copilot, WebChat      │
│  - Custom apps, Slack, Facebook      │
└──────────────────────────────────────┘
```

---

## 8. Agent Framework (AI Orchestration) Integration

The Agent Framework sample (`samples/dotnet/Agent Framework/`) shows how to combine:
- `Microsoft.Agents.Hosting.AspNetCore` for hosting
- `Microsoft.Extensions.AI` (`IChatClient`) for AI model access
- `Azure.AI.OpenAI` for Azure OpenAI
- Plugin/Tool pattern for function calling

```csharp
// Program.cs setup — Agent Framework sample
builder.Services.AddSingleton<IChatClient>(sp => {
    var config = sp.GetRequiredService<IConfiguration>();
    var client = new AzureOpenAIClient(
        new Uri(config["AIServices:AzureOpenAI:Endpoint"]),
        new AzureKeyCredential(config["AIServices:AzureOpenAI:ApiKey"]));
    return client.GetChatClient(config["AIServices:AzureOpenAI:DeploymentName"])
                 .AsIChatClient();
});

builder.AddAgent<WeatherAgent>();
```

---

## 9. Available .NET Samples

From https://github.com/microsoft/agents/tree/main/samples/dotnet:

| Sample | Description |
|---|---|
| `quickstart` | Simplest echo agent |
| `Agent Framework` | Weather agent using Agent Framework + Azure OpenAI |
| `semantic-kernel-multiturn` | Multi-turn AI with Semantic Kernel |
| `azure-ai-streaming` | Streaming OpenAI responses |
| `auto-signin` | OAuth with Graph |
| `obo-authorization` | On-behalf-of to Copilot Studio |
| `copilotstudio-client` | Console client for Copilot Studio |
| `copilotstudio-skill` | Echo bot as Copilot Studio skill |
| `RetrievalBot` | Retrieval agent with Semantic Kernel |
| `multiagent` | Multiple AgentApplication in same host |
| `GenesysHandoff` | Agent handoff pattern |

---

## 10. Current Project Context

The existing project `A2UISampe` is:
- **.NET 10.0** ASP.NET Core web project (minimal API)
- Currently only has OpenAPI configured
- No agents SDK packages installed yet
- To integrate: add `Microsoft.Agents.Hosting.AspNetCore` (requires .NET 8.0+, should work with 10.0)

---

## 11. Third-Party UI Protocol Integration Patterns

No specific examples of A2UI or similar third-party UI protocols integrated with M365 Agents SDK were found in the official samples or docs. However, the architecture is well-suited for this because:

1. The `IActivity.Value` / `IActivity.ValueType` properties are **explicitly designed** for typed programmatic payloads
2. `Attachment.Content` / `Attachment.ContentType` supports arbitrary structured objects with custom MIME types
3. `ChannelData` supports channel-specific extensions
4. The SDK is transport-agnostic — custom channels can define their own rendering logic
5. For a **custom client** (not Teams/WebChat), you can define whatever response processing you want, including full A2UI rendering

---

## References

- https://github.com/microsoft/agents — Umbrella repo (README, samples, specs)
- https://github.com/microsoft/agents-for-net — .NET SDK source (GA, v1.4)
- https://github.com/microsoft/agent-framework — Agent Framework AI orchestration
- https://learn.microsoft.com/en-us/microsoft-365/agents-sdk/ — Official documentation
- https://learn.microsoft.com/en-us/microsoft-365/agents-sdk/quickstart?pivots=dotnet — .NET Quickstart
- https://learn.microsoft.com/en-us/dotnet/api/?view=m365-agents-sdk — .NET API Reference
- https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.builder.app.agentapplication — AgentApplication class
- https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.core.models.iactivity — IActivity interface
- https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.core.models.attachment — Attachment class
- https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.core.models.messagefactory — MessageFactory class
- https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.builder.iturncontext — ITurnContext interface
- https://www.nuget.org/packages?q=Microsoft.Agents — NuGet package listing

---

## Follow-on Questions (Discovered During Research)

1. What is the exact A2UI payload schema the user intends to use? This would inform whether `Value`+`ValueType` or `Attachment` is the better pattern.
2. Does the user need multi-channel support (Teams, WebChat) or only a custom client? If custom-only, a simpler REST API might suffice alongside the activity protocol.
3. Does the user need the Agent Framework AI orchestration layer, or just the hosting/activity model to wrap their own AI logic?
4. The `Microsoft.Agents.AI.*` packages (Agent Framework) are at `1.0.0-rc5` — is the user willing to use pre-release packages?

---

## Clarifying Questions

1. **A2UI Protocol Details**: What is the specific A2UI schema/format? Is it a published specification or a custom protocol being designed? This determines how to map it to the activity model.
2. **Client/Consumer**: What client will consume the A2UI instructions? A custom web app, a Teams extension, or something else? This determines whether to use `Value`, `Attachment`, `ChannelData`, or a fully custom Activity type.
3. **AI Integration**: Does the agent need AI/LLM capabilities (e.g., Azure OpenAI for generating UI instructions), or is the UI instruction generation purely rules-based?
4. **Authentication**: Is Azure Bot Service / Entra ID authentication required, or is this initially for local/anonymous development?
5. **Streaming**: The request specified non-streaming — is streaming potentially needed later for progressive UI rendering?
