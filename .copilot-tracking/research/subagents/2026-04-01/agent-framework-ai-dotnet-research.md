# Microsoft Agent Framework .NET SDK Research

## Research Status: Complete

## Research Topics
1. Microsoft Agent Framework .NET SDK — packages, repo, agent class model
2. Agent Architecture & Request/Response — message model, tools, workflows
3. .NET Samples — code examples for agent definition and hosting
4. Hosting Pattern — ASP.NET Core hosting, endpoints
5. Key Differences from M365 Agents SDK

---

## 1. Repository & Identity

**CRITICAL DISTINCTION**: There are TWO different Microsoft "Agents" SDKs:

| SDK | Repository | Purpose | NuGet Prefix |
|-----|-----------|---------|--------------|
| **Microsoft Agent Framework** (what we want) | `microsoft/agent-framework` | AI agent building, orchestration, multi-agent workflows | `Microsoft.Agents.AI.*` |
| **M365 Agents SDK** (NOT what we want) | `microsoft/Agents` → `microsoft/Agents-for-net` | Bot Framework successor, Teams/M365 channel management | `Microsoft.Agents.Hosting.*`, `Microsoft.Agents.Builder.*` |

- **GitHub**: https://github.com/microsoft/agent-framework
- **Documentation**: https://learn.microsoft.com/agent-framework/
- **NuGet Profile**: https://www.nuget.org/profiles/MicrosoftAgentFramework
- **Status**: Public Preview (1.0.0-rc5 as of March 2026)
- **Successor to**: Semantic Kernel + AutoGen (combined by same teams)
- **Languages**: Python (50.4%) + C#/.NET (45.3%)
- **License**: MIT

---

## 2. NuGet Packages — Complete Catalog

### Core Packages (1.0.0-rc5)
| Package | Version | Downloads | Description |
|---------|---------|-----------|-------------|
| `Microsoft.Agents.AI.Abstractions` | 1.0.0-rc5 | 1.8M | Interfaces and abstractions (`AIAgent` base class, `AgentResponse`, etc.) |
| `Microsoft.Agents.AI` | 1.0.0-rc5 | 1.3M | Core functionality (`ChatClientAgent`, extension methods, middleware) |
| `Microsoft.Agents.AI.OpenAI` | 1.0.0-rc5 | 713K | OpenAI + Azure OpenAI provider support (`.AsAIAgent()` extensions) |
| `Microsoft.Agents.AI.Workflows` | 1.0.0-rc5 | 505K | Graph-based workflow orchestration |
| `Microsoft.Agents.AI.AzureAI` | 1.0.0-rc5 | 158K | Microsoft Foundry / Azure AI agent support |
| `Microsoft.Agents.AI.Anthropic` | 1.0.0-rc5 | 30K | Anthropic Claude support |
| `Microsoft.Agents.AI.Declarative` | 1.0.0-rc5 | 6K | Declarative agent definitions |
| `Microsoft.Agents.AI.Workflows.Declarative` | 1.0.0-rc5 | 23K | Declarative workflow definitions |

### Hosting Packages (1.0.0-preview)
| Package | Version | Description |
|---------|---------|-------------|
| `Microsoft.Agents.AI.Hosting` | 1.0.0-preview.260330.1 | Core hosting (`builder.AddAIAgent()`) |
| `Microsoft.Agents.AI.Hosting.A2A` | 1.0.0-preview.260330.1 | A2A protocol support |
| `Microsoft.Agents.AI.Hosting.A2A.AspNetCore` | 1.0.0-preview.260330.1 | A2A hosting in ASP.NET Core (`app.MapA2A()`) |
| `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore` | 1.0.0-preview.260330.1 | AG-UI protocol hosting in ASP.NET Core |
| `Microsoft.Agents.AI.Hosting.OpenAI` | 1.0.0-alpha.260330.1 | OpenAI-compatible endpoint hosting |
| `Microsoft.Agents.AI.Hosting.AzureFunctions` | (project ref) | Azure Functions Durable Agents hosting |

### Other Packages
| Package | Version | Description |
|---------|---------|-------------|
| `Microsoft.Agents.AI.A2A` | 1.0.0-preview.260330.1 | Agent-to-Agent protocol |
| `Microsoft.Agents.AI.AGUI` | 1.0.0-preview.260330.1 | Agent-User Interaction protocol |
| `Microsoft.Agents.AI.AzureAI.Persistent` | 1.0.0-preview.260330.1 | Foundry Persistent Agents |
| `Microsoft.Agents.AI.DevUI` | 1.0.0-preview.260330.1 | Developer UI for testing |
| `Microsoft.Agents.AI.DurableTask` | 1.0.0-preview.260330.1 | Durable agent execution |
| `Microsoft.Agents.AI.CopilotStudio` | 1.0.0-preview.260330.1 | Copilot Studio integration |
| `Microsoft.Agents.AI.GitHub.Copilot` | 1.0.0-preview.260330.1 | GitHub Copilot SDK integration |

**Install command**: `dotnet add package Microsoft.Agents.AI.OpenAI --prerelease`

---

## 3. Agent Class Model & Architecture

### Core Abstractions

**`AIAgent`** — Base class for all agents. All agents derive from this. Provides:
- `RunAsync(messages, session?, options?)` → `AgentResponse`
- `RunStreamingAsync(messages, session?, options?)` → `IAsyncEnumerable<AgentResponseUpdate>`
- `RunAsync(string)` → `string` (convenience overload)
- `RunAsync<T>(string)` → `AgentResponse<T>` (structured output)
- `AsAIFunction()` — convert agent to a function tool for composition
- `CreateSessionAsync()` / `DeserializeSessionAsync()` — session management

**`ChatClientAgent`** — The primary agent implementation for any `IChatClient` provider. Supports:
- Function calling
- Multi-turn conversations
- Custom service tools (MCP, Code Execution)
- Structured output
- Middleware pipeline

**`AgentSession`** — Tracks conversation state, message history. Implementations:
- `InMemoryAgentSession` — stores chat history in memory, serializable to JSON
- `ServiceIdAgentSession` — external chat history storage via ID

### Creating an Agent (Simplest Pattern)

```csharp
using Microsoft.Agents.AI;
using Azure.AI.OpenAI;
using Azure.Identity;

AIAgent agent = new AzureOpenAIClient(
        new Uri(endpoint), new DefaultAzureCredential())
    .GetChatClient("gpt-4o-mini")
    .AsAIAgent(instructions: "You are a helpful assistant.", name: "MyAgent");
```

Key extension methods:
- `.AsAIAgent()` — on `ChatClient` (OpenAI/Azure OpenAI) or `IChatClient`
- `.AsIChatClient()` — convert OpenAI `ChatClient` to `IChatClient`
- `.AsAIAgent()` — on `AIProjectClient` (Foundry)

### Provider-Specific Creation Patterns

**Azure OpenAI (Chat Completion)**:
```csharp
AIAgent agent = new AzureOpenAIClient(new Uri(endpoint), new DefaultAzureCredential())
    .GetChatClient(deploymentName)
    .AsAIAgent(instructions: "...", name: "...");
```

**OpenAI (Direct)**:
```csharp
AIAgent agent = new OpenAIClient("<apikey>")
    .GetResponsesClient("gpt-4o-mini")
    .AsAIAgent(name: "...", instructions: "...");
```

**Foundry (Azure AI Project)**:
```csharp
AIAgent agent = new AIProjectClient(new Uri(endpoint), new DefaultAzureCredential())
    .AsAIAgent(model: deploymentName, name: "...", instructions: "...");
```

**Foundry Persistent Agent**:
```csharp
var client = new PersistentAgentsClient(serviceUrl, new DefaultAzureCredential());
AIAgent agent = await client.CreateAIAgentAsync(model: deploymentName, name: "...", instructions: "...");
```

**Custom Agent** (subclass `AIAgent`):
```csharp
internal sealed class MyAgent : AIAgent
{
    public override Task<AgentSession> CreateSessionAsync(CancellationToken ct)
        => Task.FromResult<AgentSession>(new InMemoryAgentSession());

    public override Task<AgentSession> DeserializeSessionAsync(JsonElement state, JsonSerializerOptions? opts, CancellationToken ct)
        => Task.FromResult<AgentSession>(new InMemoryAgentSession(state, opts));

    public override async Task<AgentResponse> RunAsync(IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options, CancellationToken ct)
    {
        // Custom logic here
        return new AgentResponse
        {
            AgentId = this.Id,
            ResponseId = Guid.NewGuid().ToString(),
            Messages = responseMessages
        };
    }

    public override async IAsyncEnumerable<AgentResponseUpdate> RunStreamingAsync(...)
    {
        // Custom streaming logic
        yield return new AgentResponseUpdate { ... };
    }
}
```

---

## 4. Request/Response Model

### Message Types (from `Microsoft.Extensions.AI`)

- `ChatMessage` — input/output wrapper containing `AIContent` items
- `TextContent` — text data (user input, agent response text)
- `DataContent` — binary content (images, audio, video)
- `UriContent` — hosted content URLs
- `FunctionCallContent` — tool invocation request from inference service
- `FunctionResultContent` — result of tool invocation

### Response Types

**Non-streaming**: `AgentResponse`
```csharp
AgentResponse response = await agent.RunAsync("What is AI?");
string text = response.Text;                    // Aggregated text result
IList<ChatMessage> messages = response.Messages; // All content (including tool calls, reasoning, etc.)
```

**Streaming**: `AgentResponseUpdate`
```csharp
await foreach (var update in agent.RunStreamingAsync("Tell me a fact."))
{
    Console.Write(update.Text);     // Partial text
    var contents = update.Contents;  // All content items
}
```

**Structured Output**: `AgentResponse<T>`
```csharp
// Method 1: Generic RunAsync<T>
AgentResponse<CityInfo> response = await agent.RunAsync<CityInfo>("Capital of France?");
CityInfo city = response.Result;

// Method 2: ResponseFormat in ChatOptions
var agent = chatClient.AsAIAgent(new ChatClientAgentOptions()
{
    ChatOptions = new()
    {
        Instructions = "...",
        ResponseFormat = ChatResponseFormat.ForJsonSchema<CityInfo>()
    }
});
AgentResponse response = await agent.RunAsync("...");
CityInfo city = JsonSerializer.Deserialize<CityInfo>(response.Text);
```

---

## 5. Function Tools

Tools are defined using `AIFunctionFactory.Create()` from `Microsoft.Extensions.AI`:

```csharp
using System.ComponentModel;
using Microsoft.Extensions.AI;

[Description("Get the weather for a given location.")]
static string GetWeather([Description("The location")] string location)
    => $"The weather in {location} is cloudy.";

AIAgent agent = chatClient.AsAIAgent(
    instructions: "You are a helpful assistant",
    tools: [AIFunctionFactory.Create(GetWeather)]);
```

### Agent as Function Tool
```csharp
AIAgent weatherAgent = chatClient.AsAIAgent(name: "WeatherAgent", tools: [...]);
AIAgent mainAgent = chatClient.AsAIAgent(
    instructions: "...",
    tools: [weatherAgent.AsAIFunction()]);
```

### Tool Types Supported
| Tool | Chat Completion | Responses | Assistants |
|------|----------------|-----------|------------|
| Function Tools | Yes | Yes | Yes |
| Tool Approval (HITL) | No | Yes | Yes |
| Code Interpreter | No | Yes | Yes |
| File Search | No | Yes | Yes |
| Web Search | Yes | Yes | No |
| Hosted MCP Tools | No | Yes | Yes |
| Local MCP Tools | Yes | Yes | Yes |

---

## 6. Hosting Patterns (.NET)

### Pattern A: ASP.NET Core with A2A Protocol (RECOMMENDED for HTTP)

This is the primary ASP.NET Core hosting pattern. Uses `Microsoft.Agents.AI.Hosting.A2A.AspNetCore`.

```csharp
using A2A.AspNetCore;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

string endpoint = builder.Configuration["AZURE_OPENAI_ENDPOINT"]!;
string deploymentName = builder.Configuration["AZURE_OPENAI_DEPLOYMENT_NAME"]!;

IChatClient chatClient = new AzureOpenAIClient(
        new Uri(endpoint), new DefaultAzureCredential())
    .GetChatClient(deploymentName)
    .AsIChatClient();
builder.Services.AddSingleton(chatClient);

// Register the agent
var pirateAgent = builder.AddAIAgent("pirate", instructions: "You are a pirate.");

var app = builder.Build();

// Expose via A2A protocol
app.MapA2A(pirateAgent, path: "/a2a/pirate", agentCard: new()
{
    Name = "Pirate Agent",
    Description = "An agent that speaks like a pirate.",
    Version = "1.0"
});

app.Run();
```

**Endpoints exposed by A2A**:
- `POST /a2a/pirate/v1/message:stream` — send message to agent (streaming)
- `GET /a2a/pirate/v1/card` — get agent card (discovery)

**A2A Request format**:
```json
{
  "message": {
    "kind": "message",
    "role": "user",
    "parts": [{ "kind": "text", "text": "Hello!" }],
    "messageId": null,
    "contextId": "conversation-1"
  }
}
```

**A2A Response format**:
```json
{
  "kind": "message",
  "role": "agent",
  "parts": [{ "kind": "text", "text": "Arrr!" }],
  "messageId": "chatcmpl-xxx",
  "contextId": "conversation-1"
}
```

### Pattern B: Azure Functions (Durable Agents)

Uses `Microsoft.Agents.AI.Hosting.AzureFunctions`:

```csharp
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting.AzureFunctions;
using Microsoft.Azure.Functions.Worker.Builder;

AIAgent agent = new AzureOpenAIClient(new Uri(endpoint), new DefaultAzureCredential())
    .GetChatClient(deploymentName)
    .AsAIAgent(name: "HostedAgent", instructions: "You are a helpful assistant.");

using IHost app = FunctionsApplication
    .CreateBuilder(args)
    .ConfigureFunctionsWebApplication()
    .ConfigureDurableAgents(options =>
        options.AddAIAgent(agent, timeToLive: TimeSpan.FromHours(1)))
    .Build();
app.Run();
```

**Endpoint**: `POST http://localhost:7071/api/agents/HostedAgent/run`

### Pattern C: Multiple Agents (ASP.NET Core)
```csharp
var mathAgent = builder.AddAIAgent("math", instructions: "You are a math expert.");
var scienceAgent = builder.AddAIAgent("science", instructions: "You are a science expert.");

app.MapA2A(mathAgent, "/a2a/math");
app.MapA2A(scienceAgent, "/a2a/science");
```

### Key NuGet Packages for Hosting
```xml
dotnet add package Microsoft.Agents.AI.Hosting.A2A.AspNetCore --prerelease
dotnet add package Azure.AI.OpenAI --prerelease
dotnet add package Azure.Identity
dotnet add package Microsoft.Extensions.AI
dotnet add package Microsoft.Extensions.AI.OpenAI --prerelease
```

---

## 7. Returning Custom Structured Data (A2UI Integration)

### For Custom Agent Response Data

**Option 1: Structured Output with `RunAsync<T>`**
```csharp
public class A2UIResponse
{
    [JsonPropertyName("text")] public string? Text { get; set; }
    [JsonPropertyName("widgets")] public List<Widget>? Widgets { get; set; }
}

AgentResponse<A2UIResponse> response = await agent.RunAsync<A2UIResponse>("Show dashboard");
A2UIResponse payload = response.Result;
```

**Option 2: ResponseFormat on ChatOptions**
```csharp
AIAgent agent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
    ChatOptions = new()
    {
        Instructions = "Return JSON with text and widgets fields.",
        ResponseFormat = ChatResponseFormat.ForJsonSchema<A2UIResponse>()
    }
});
var response = await agent.RunAsync("Show dashboard");
var payload = JsonSerializer.Deserialize<A2UIResponse>(response.Text);
```

**Option 3: Custom Agent with Full Control**
Subclass `AIAgent` and return any data in `AgentResponse.Messages` as `TextContent` with serialized JSON, or use custom `AIContent` subclasses.

**Option 4: Wrap in Plain ASP.NET Core**
If A2A protocol is not needed, wrap the agent call in a minimal API endpoint:
```csharp
app.MapPost("/api/agent/run", async (AgentRequest req, AIAgent agent) =>
{
    var response = await agent.RunAsync(req.Message);
    return Results.Ok(new { text = response.Text });
});
```

---

## 8. Key Differences: Agent Framework vs M365 Agents SDK

| Aspect | Microsoft Agent Framework | M365 Agents SDK |
|--------|--------------------------|-----------------|
| **Purpose** | AI agent building & orchestration | Bot/agent channel hosting (Teams, Copilot) |
| **Repository** | `microsoft/agent-framework` | `microsoft/Agents` → `microsoft/Agents-for-net` |
| **NuGet Prefix** | `Microsoft.Agents.AI.*` | `Microsoft.Agents.Hosting.*`, `Microsoft.Agents.Builder.*` |
| **Base Class** | `AIAgent` | `AgentApplication` |
| **Core Concepts** | `RunAsync()`, `AgentResponse`, `ChatMessage` | `OnActivity()`, `ITurnContext`, `IActivity` |
| **Message Model** | `Microsoft.Extensions.AI.ChatMessage` | `Microsoft.Agents.Core.Models.IActivity` |
| **Agent Creation** | `.AsAIAgent()` extension methods | `new AgentApplication()` builder pattern |
| **Hosting** | `MapA2A()`, Azure Functions Durable | Azure Bot Service, custom HTTP adapter |
| **AI Integration** | First-class (`IChatClient`, LLM tools) | Bring-your-own (via Semantic Kernel or custom) |
| **Multi-Agent** | Built-in workflows, graph-based orchestration | Manual coordination |
| **Protocol** | A2A, AG-UI, custom HTTP | Bot Framework protocol |
| **Lineage** | Semantic Kernel + AutoGen successor | Bot Framework v4 successor |
| **Target Framework** | .NET 8.0+, .NET Standard 2.0, .NET FW 4.7.2 | .NET 8.0+ |

---

## 9. Middleware & Pipeline

Agents support middleware for intercepting and transforming requests/responses:

```csharp
agent = agent
    .AsBuilder()
    .UseStructuredOutput(chatClient)
    .Use(customMiddleware, null)
    .Build();
```

---

## 10. Samples Structure (GitHub)

```
dotnet/samples/
├── 01-get-started/
│   ├── 01_hello_agent/          # Basic agent creation
│   ├── 02_add_tools/            # Adding function tools
│   ├── 03_multi_turn/           # Multi-turn conversations
│   ├── 04_memory/               # Agent memory
│   ├── 05_first_workflow/       # Basic workflow
│   └── 06_host_your_agent/      # Azure Functions hosting
├── 02-agents/
│   ├── Agents/                  # 19 step-by-step samples
│   │   ├── Agent_Step01_UsingFunctionToolsWithApprovals
│   │   ├── Agent_Step02_StructuredOutput
│   │   ├── Agent_Step06_DependencyInjection
│   │   ├── Agent_Step07_AsMcpTool
│   │   ├── Agent_Step11_Middleware
│   │   ├── Agent_Step16_Declarative
│   │   └── ...
│   └── AgentProviders/          # Provider-specific samples
├── 03-workflows/                # Workflow orchestration
├── 04-hosting/
│   ├── A2A/                     # A2A protocol hosting
│   │   ├── A2AAgent_AsFunctionTools
│   │   └── A2AAgent_PollingForTaskCompletion
│   ├── DurableAgents/           # Azure Functions durable
│   └── DurableWorkflows/        # Durable workflows
└── 05-end-to-end/               # Full application demos
```

---

## References

- GitHub Repository: https://github.com/microsoft/agent-framework
- Documentation: https://learn.microsoft.com/en-us/agent-framework/
- Overview: https://learn.microsoft.com/en-us/agent-framework/overview/agent-framework-overview
- Your First Agent: https://learn.microsoft.com/en-us/agent-framework/get-started/your-first-agent
- Agent Types: https://learn.microsoft.com/en-us/agent-framework/agents/
- Running Agents: https://learn.microsoft.com/en-us/agent-framework/agents/running-agents
- Custom Agents: https://learn.microsoft.com/en-us/agent-framework/agents/providers/custom
- Function Tools: https://learn.microsoft.com/en-us/agent-framework/agents/tools/function-tools
- Tools Overview: https://learn.microsoft.com/en-us/agent-framework/agents/tools/
- Providers: https://learn.microsoft.com/en-us/agent-framework/agents/providers/
- A2A Integration: https://learn.microsoft.com/en-us/agent-framework/integrations/a2a
- Integrations: https://learn.microsoft.com/en-us/agent-framework/integrations/
- NuGet Profile: https://www.nuget.org/profiles/MicrosoftAgentFramework
- Structured Output Sample: https://github.com/microsoft/agent-framework/tree/main/dotnet/samples/02-agents/Agents/Agent_Step02_StructuredOutput
- Hosting Sample: https://github.com/microsoft/agent-framework/tree/main/dotnet/samples/01-get-started/06_host_your_agent

---

## Follow-on Questions

1. What is the exact `builder.AddAIAgent()` implementation? Does it require `IChatClient` to be registered in DI, or does it accept the agent directly?
2. How does AG-UI integration differ from A2A for frontend UI scenarios? AG-UI package exists (`Microsoft.Agents.AI.Hosting.AGUI.AspNetCore`) but docs are thin.
3. What does `Microsoft.Agents.AI.Hosting.OpenAI` provide — does it expose OpenAI-compatible endpoints for self-hosting?
4. How does the middleware pipeline interact with structured output in custom scenarios?
5. How do workflows connect to hosting — can a workflow be exposed as a single A2A endpoint?

---

## Clarifying Questions

1. **For A2UI integration specifically**: Are you planning to use A2A protocol for the agent HTTP communication, or do you want a simpler custom REST endpoint that wraps `agent.RunAsync()` calls?
2. **Structured response format**: Should the agent return A2A-protocol-compliant messages, or a custom JSON structure (like `{ "text": "...", "widgets": [...] }`)?
3. **Hosting preference**: Azure Functions Durable Agents, or plain ASP.NET Core minimal API?
