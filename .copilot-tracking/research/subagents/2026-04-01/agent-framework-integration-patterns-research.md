# Agent Framework Integration Patterns Research

## Research Status: Complete

## Research Topics

1. DeliveryMode "expectReplies" in Microsoft Agent Framework
2. Returning Custom Structured JSON from agents
3. Agent Framework + Custom REST API Co-existence
4. Practical Architecture Options for A2UI JSON request/response

---

## Topic 1: DeliveryMode "expectReplies"

### Source: Activity Protocol Specification

From `specs/activity/protocol-activity.md` in the `microsoft/Agents` repo:

> The `deliveryMode` field contains any one of an enumerated set of values to signal to the recipient alternate delivery paths for the activity or response. The value of the `deliveryMode` field is of type string, with defined values of `normal` and `expectReplies`. The default value is `normal`.
>
> Activities with a `deliveryMode` of `expectReplies` differ only in their requirement to return a response payload back to the caller synchronously, as a direct response to the initial request.

### Key Protocol Requirements (A3110-A3116)

- **A3110**: Senders SHOULD only send defined values (`normal`, `expectReplies`)
- **A3111**: Receivers SHOULD interpret undefined values as `normal`
- **A3112**: Receivers SHOULD reject activities with `deliveryMode` of `expectReplies` if they do not support synchronous responses
- **A3113**: Receivers SHOULD NOT reply with asynchronous responses to activities with `deliveryMode` of `expectReplies`
- **A3114**: Senders MUST NOT include `deliveryMode` of `expectReplies` on Invoke activities unless the Invoke profile explicitly allows it
- **A3115**: Senders MUST establish whether a receiver understands `deliveryMode` of `expectReplies` prior to sending
- **A3116**: Agents SHOULD NOT send activities with `deliveryMode` of `expectReplies` to channels

### How It Works

When a client sends a message activity with `deliveryMode: "expectReplies"`:

1. The activity is sent as a POST to the agent's `/api/messages` endpoint
2. Instead of the agent sending replies asynchronously via the `serviceUrl` callback, the response activities are collected
3. The HTTP response to the original POST contains the collected activities as an `InvokeResponse` body
4. The response format wraps the reply activities in a JSON envelope

### .NET SDK: Activity.DeliveryMode Property

From the .NET API reference (`Microsoft.Agents.Core.Models.Activity`):

> **DeliveryMode** - The DeliveryMode field contains any one of an enumerated set of values to signal to the recipient alternate delivery paths for the Activity or response. The value of the deliveryMode field is of type string, with defined values of 'normal', 'notification' and 'expectReplies'. The default value is normal.

### Practical Implication

The `expectReplies` delivery mode is designed for synchronous request/response patterns — exactly what we need for A2UI. However, it is a **channel-level concept**: the channel sends the activity with `expectReplies` and the agent framework collects the responses. The agent code itself does not typically see or handle `expectReplies` directly — the middleware/adapter handles the response buffering.

This means: **A custom caller using `expectReplies` would need to implement the Bot Framework REST protocol** (send a POST with proper Activity JSON, handle auth tokens, etc.). For a service-to-service call within the same app, this is overly complex.

---

## Topic 2: Returning Custom Structured JSON

### Activity.Value + ValueType

From the Activity Protocol spec:

> **ValueType**: The `valueType` field is a string type which contains a unique value which identifies the shape of the `value` object.
>
> **Value**: The `value` field contains a programmatic payload specific to the activity being sent. Its meaning and format are defined in other sections of this document.
>
> **A3080**: Senders SHOULD NOT include `value` fields of primitive types. `value` fields SHOULD be complex types or omitted.

#### Usage Pattern

An agent can return structured data via `Activity.Value` + `Activity.ValueType`:

```csharp
agent.OnActivity(ActivityTypes.Message, async (turnContext, turnState, cancellationToken) =>
{
    var a2uiPayload = new
    {
        type = "a2ui",
        version = "1.0",
        instructions = new[] {
            new { action = "render", component = "form", props = new { title = "Hello" } }
        }
    };

    var reply = MessageFactory.Text("Here is your A2UI response");
    reply.ValueType = "application/vnd.a2ui+json";
    reply.Value = a2uiPayload;

    await turnContext.SendActivityAsync(reply, cancellationToken);
});
```

This approach works within the Activity protocol. Consumers who understand the `valueType` can extract and process `Value` as structured JSON. Text-only consumers see the `Text` field as a fallback.

### Using Attachments with Custom ContentType

From the Activity Protocol spec on Attachments:

> **ContentType**: The `contentType` field describes the MIME media type of the content of the attachment.
> **Content**: When present, the `content` field contains a structured JSON object attachment.

```csharp
var reply = MessageFactory.Text("Here is your A2UI response");
reply.Attachments = new List<Attachment>
{
    new Attachment
    {
        ContentType = "application/vnd.a2ui+json",
        Content = JObject.FromObject(a2uiPayload)
    }
};
await turnContext.SendActivityAsync(reply, cancellationToken);
```

### Using Event Activities

Event activities are designed for structured programmatic data:

```csharp
var eventActivity = new Activity
{
    Type = ActivityTypes.Event,
    Name = "a2ui.response",
    ValueType = "application/vnd.a2ui+json",
    Value = a2uiPayload
};
await turnContext.SendActivityAsync(eventActivity, cancellationToken);
```

### Voice Message Pattern (Reference Example)

The spec documents Voice Messages which use a similar `valueType` + `value` pattern:
```json
{
    "type": "message",
    "valueType": "application/vnd.microsoft.activity.voice+json",
    "value": {
        "contentType": "audio/webm",
        "contentUrl": "data:audio/webm;base64,..."
    }
}
```

This validates that custom `valueType` + `value` patterns are a designed extension point.

---

## Topic 3: Agent Framework + Custom REST API Co-existence

### Architecture Evidence

From the quickstart sample `Program.cs`:

```csharp
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient();
builder.AddAgentApplicationOptions();
builder.AddAgent<MyAgent>();
builder.Services.AddSingleton<IStorage, MemoryStorage>();
builder.Services.AddControllers();
builder.Services.AddAgentAspNetAuthentication(builder.Configuration);

WebApplication app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapAgentRootEndpoint();
app.MapAgentApplicationEndpoints(requireAuth: !app.Environment.IsDevelopment());
app.Run();
```

**Key Observations:**

1. The Agent SDK uses standard ASP.NET Core middleware and routing
2. `MapAgentApplicationEndpoints()` maps agent-specific routes (e.g., `/api/messages`)
3. `AddControllers()` is already included — the app supports standard MVC controllers
4. Custom endpoints (MinimalAPI `app.MapGet/MapPost` or Controllers) can coexist alongside agent endpoints
5. The agent is registered as a DI service and can be resolved from `IServiceProvider`

### Can Custom REST Endpoints Coexist?

**Yes, absolutely.** The ASP.NET Core host can serve both:

```csharp
// Agent Framework endpoints
app.MapAgentApplicationEndpoints(requireAuth: !app.Environment.IsDevelopment());

// Custom A2UI REST endpoints
app.MapPost("/api/a2ui", async (A2UIRequest request, IServiceProvider sp) =>
{
    // Custom logic here
    return Results.Json(a2uiResponse);
});
```

### Can We Invoke the Agent Programmatically?

The agent is an instance of `AgentApplication` which processes turns via `ITurnContext`. Programmatically invoking it requires creating a proper turn context with an adapter, which is complex but possible. The simpler path for an internal REST endpoint is to:

1. Share the AI/LLM service layer between the agent and the REST endpoint
2. Use the agent only for channel-based interactions (Teams, WebChat, etc.)
3. Use the REST endpoint for direct A2UI JSON responses

### NuGet Packages (v1.4)

From the QuickStart.csproj:
```xml
<PackageReference Include="Microsoft.Agents.Authentication.Msal" Version="1.4.*" />
<PackageReference Include="Microsoft.Agents.Hosting.AspNetCore" Version="1.4.*" />
```

---

## Topic 4: Architecture Options Evaluation

### Constraints Recap

- .NET 10 ASP.NET Core (note: SDK samples target .NET 8, but the API surface is compatible)
- Must return A2UI JSON in request/response (synchronous, not streaming)
- Must integrate with Microsoft Agent Framework
- A separate service consumes the A2UI instructions

### Option A: Agent Returns A2UI JSON via Activity.Value + ValueType

**Pattern**: Agent receives message activities via standard channels. Agent returns A2UI JSON inside `Activity.Value` with a custom `Activity.ValueType` (e.g., `application/vnd.a2ui+json`).

```csharp
public class MyAgent : AgentApplication
{
    public MyAgent(AgentApplicationOptions options) : base(options)
    {
        OnActivity(ActivityTypes.Message, OnMessageAsync, rank: RouteRank.Last);
    }

    private async Task OnMessageAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken ct)
    {
        var a2uiPayload = GenerateA2UI(turnContext.Activity.Text);

        var reply = MessageFactory.Text("A2UI response generated");
        reply.ValueType = "application/vnd.a2ui+json";
        reply.Value = a2uiPayload;

        await turnContext.SendActivityAsync(reply, ct);
    }
}
```

**Evaluation:**

| Criteria | Rating | Notes |
|---|---|---|
| Complexity | Medium | Must use Bot Framework REST protocol or WebChat/Direct Line to call the agent |
| Alignment with Agent Framework | **High** | Uses standard Activity protocol extension points |
| Ease of consuming by renderer | **Low-Medium** | Consumer must understand Activity protocol, extract `Value` from the response activity |
| Works with SDK 1.4 | **Yes** | `Value` and `ValueType` are standard properties |

**Pros**: Fully aligned with Microsoft Agent Framework patterns; works with all channels (Teams, WebChat); future-proof.

**Cons**: The consumer must speak Bot Framework protocol to call the agent and extract the A2UI payload from the Activity. Adds protocol overhead for what is essentially a REST API call. Requires Direct Line channel or similar for programmatic access.

### Option B: Custom REST Endpoint + Internal Agent Invocation

**Pattern**: Custom REST endpoint receives A2UI request, internally invokes the agent (or shares its AI logic), extracts the response, and returns A2UI JSON directly.

```csharp
// Program.cs
builder.AddAgent<MyAgent>();

app.MapPost("/api/a2ui", async (A2UIRequest request, MyAIService aiService) =>
{
    var a2uiResponse = await aiService.GenerateA2UI(request);
    return Results.Json(a2uiResponse);
});

app.MapAgentApplicationEndpoints(requireAuth: !app.Environment.IsDevelopment());
```

**Evaluation:**

| Criteria | Rating | Notes |
|---|---|---|
| Complexity | **Low-Medium** | Simple REST endpoint; share AI service layer |
| Alignment with Agent Framework | **Medium** | Agent Framework still present for channel-based interactions |
| Ease of consuming by renderer | **High** | Consumer receives clean A2UI JSON via standard REST |
| Works with SDK 1.4 | **Yes** | Standard ASP.NET Core co-hosting |

**Pros**: Clean separation — channels use the agent, internal services use the REST endpoint. Consumer gets pure A2UI JSON without protocol overhead. Simple to implement and test.

**Cons**: AI/LLM logic may be duplicated between agent and REST endpoint unless properly factored into a shared service layer. Agent conversation state (turns, memory) not available to the REST endpoint unless manually managed.

### Option C: Direct REST API with AI/LLM (No Agent Protocol)

**Pattern**: Skip the Agent Framework entirely. Build a pure REST API with AI/LLM integration that returns A2UI JSON directly.

```csharp
builder.Services.AddSingleton<IChatClient>(sp =>
    new AzureOpenAIClient(endpoint, credential).GetChatClient("gpt-4o"));

app.MapPost("/api/a2ui", async (A2UIRequest request, IChatClient chatClient) =>
{
    var response = await chatClient.CompleteAsync(request.Prompt);
    var a2uiPayload = ParseToA2UI(response);
    return Results.Json(a2uiPayload);
});
```

**Evaluation:**

| Criteria | Rating | Notes |
|---|---|---|
| Complexity | **Low** | Simplest approach — standard REST API |
| Alignment with Agent Framework | **None** | Does not use Agent Framework at all |
| Ease of consuming by renderer | **High** | Pure REST, pure A2UI JSON |
| Works with SDK 1.4 | **N/A** | Does not use the SDK |

**Pros**: Simplest possible implementation. No protocol overhead. Clean A2UI JSON responses.

**Cons**: No Agent Framework integration. Cannot use channels (Teams, WebChat, Copilot) without separate agent implementation. Loses conversation state management, turn handling, and multi-channel capabilities.

---

## Recommended Approach

### **Option B is the recommended approach** with the following architecture:

```
┌──────────────────────────────────────────────────┐
│  ASP.NET Core Host (.NET 10)                     │
│                                                  │
│  ┌─────────────────────────────────────────────┐ │
│  │  Shared AI/LLM Service Layer                │ │
│  │  (IChatClient, prompt management,           │ │
│  │   A2UI generation logic)                    │ │
│  └──────────┬─────────────────┬────────────────┘ │
│             │                 │                   │
│  ┌──────────▼──────────┐  ┌──▼───────────────┐  │
│  │  AgentApplication   │  │  /api/a2ui       │  │
│  │  (MyAgent)          │  │  REST Endpoint   │  │
│  │                     │  │                  │  │
│  │  /api/messages      │  │  Returns pure    │  │
│  │  Activity Protocol  │  │  A2UI JSON       │  │
│  │                     │  │                  │  │
│  │  For: Teams,        │  │  For: A2UI       │  │
│  │  WebChat, Copilot   │  │  rendering       │  │
│  │                     │  │  service          │  │
│  └─────────────────────┘  └──────────────────┘  │
└──────────────────────────────────────────────────┘
```

**Why Option B:**

1. **Best of both worlds** — you get Agent Framework for channels (Teams, WebChat, Copilot) AND a clean REST endpoint for the A2UI rendering service
2. **Clean consumer experience** — the rendering service calls a simple REST endpoint and gets pure A2UI JSON, no Activity protocol parsing needed
3. **Shared logic** — both the agent and the REST endpoint use the same AI/LLM service layer, eliminating duplication
4. **Does work with Microsoft Agents SDK 1.4** — simply co-hosts endpoints in the same ASP.NET Core app
5. **Simple to implement** — the REST endpoint is a standard MinimalAPI or Controller endpoint

---

## Code Examples

### Quickstart Program.cs (SDK 1.4, from official sample)

```csharp
using QuickStart;
using Microsoft.Agents.Hosting.AspNetCore;
using Microsoft.Agents.Storage;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient();
builder.AddAgentApplicationOptions();
builder.AddAgent<MyAgent>();
builder.Services.AddSingleton<IStorage, MemoryStorage>();
builder.Services.AddControllers();
builder.Services.AddAgentAspNetAuthentication(builder.Configuration);

WebApplication app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapAgentRootEndpoint();
app.MapAgentApplicationEndpoints(requireAuth: !app.Environment.IsDevelopment());
app.Urls.Add("http://localhost:3978");
app.Run();
```

### MyAgent.cs (SDK 1.4, from official sample)

```csharp
using Microsoft.Agents.Builder;
using Microsoft.Agents.Builder.App;
using Microsoft.Agents.Builder.State;
using Microsoft.Agents.Core.Models;

public class MyAgent : AgentApplication
{
    public MyAgent(AgentApplicationOptions options) : base(options)
    {
        OnConversationUpdate(ConversationUpdateEvents.MembersAdded, WelcomeMessageAsync);
        OnActivity(ActivityTypes.Message, OnMessageAsync, rank: RouteRank.Last);
    }

    private async Task WelcomeMessageAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken ct)
    {
        foreach (ChannelAccount member in turnContext.Activity.MembersAdded)
        {
            if (member.Id != turnContext.Activity.Recipient.Id)
                await turnContext.SendActivityAsync(MessageFactory.Text("Hello and Welcome!"), ct);
        }
    }

    private async Task OnMessageAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken ct)
    {
        await turnContext.SendActivityAsync($"You said: {turnContext.Activity.Text}", cancellationToken: ct);
    }
}
```

### QuickStart.csproj (NuGet packages)

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
    <PropertyGroup>
        <TargetFramework>net8.0</TargetFramework>
    </PropertyGroup>
    <ItemGroup>
        <PackageReference Include="Microsoft.Agents.Authentication.Msal" Version="1.4.*" />
        <PackageReference Include="Microsoft.Agents.Hosting.AspNetCore" Version="1.4.*" />
    </ItemGroup>
</Project>
```

---

## Key References

- Activity Protocol Spec: https://github.com/microsoft/Agents/blob/main/specs/activity/protocol-activity.md
- .NET SDK Repository: https://github.com/microsoft/Agents-for-net (v1.4 GA)
- Official Docs: https://learn.microsoft.com/en-us/microsoft-365/agents-sdk/
- .NET API Reference: https://learn.microsoft.com/en-us/dotnet/api/?view=m365-agents-sdk
- Activity Protocol Docs: https://learn.microsoft.com/en-us/microsoft-365/agents-sdk/activity-protocol
- Quickstart Sample: https://github.com/microsoft/Agents/tree/main/samples/dotnet/quickstart
- Agent Framework Sample: https://github.com/microsoft/Agents/tree/main/samples/dotnet/Agent%20Framework
- NuGet Packages: https://www.nuget.org/packages?q=microsoft.agents

---

## Gaps and Unresolved Questions

1. **InvokeResponse internal API**: The exact internal API for `Activity.CreateInvokeResponseActivity()` was not fully explored. The `expectReplies` response wrapping is handled by the adapter, not user code.

2. **.NET 10 compatibility**: The SDK samples target .NET 8.0. The SDK should work on .NET 10 since it targets `netstandard2.0`/`net8.0`, but explicit .NET 10 testing was not confirmed in docs. The `Microsoft.Agents.Hosting.AspNetCore` package may need to be verified for .NET 10 TFM compatibility.

3. **Programmatic agent invocation**: There is no documented public API for invoking an `AgentApplication` programmatically from within the same process without going through an adapter. The recommended pattern is to share the AI service layer rather than invoking the agent directly.

4. **Direct Line / WebChat for programmatic access**: If Option A were chosen, the consumer would need to use Direct Line REST API or WebSocket to communicate with the agent. This adds significant complexity for what is a simple request/response.

5. **Agent Framework (microsoft/agent-framework)**: This is a separate repo/package from the Agents SDK. It provides orchestration (IChatClient, tools/plugins) on top of the Agents SDK. The Agent Framework sample shows integration with Azure OpenAI via `Microsoft.Extensions.AI`.
