# Agent Framework API Verification — Subagent Research

## Research Topics

1. Microsoft Agent Framework NuGet Package Compatibility with .NET 10
2. Agent Framework `AsAIAgent()` Extension Method
3. `AIFunctionFactory.Create()` Usage
4. Agent Framework DI Registration

---

## Topic 1: NuGet Package Verification

### Findings

All seven packages exist on NuGet and are compatible with .NET 10 (net10.0).

| Package | Latest Version | Status | Target Frameworks | .NET 10 Compatible |
|---------|---------------|--------|-------------------|-------------------|
| `Microsoft.Agents.AI` | **1.0.0-rc5** | Prerelease | .NET 8.0+, .NET Standard 2.0, .NET Framework 4.7.2+ | **Yes** |
| `Microsoft.Agents.AI.Abstractions` | **1.0.0-rc5** | Prerelease | .NET 8.0+, .NET Standard 2.0, .NET Framework 4.7.2+ | **Yes** |
| `Microsoft.Agents.AI.OpenAI` | **1.0.0-rc5** | Prerelease | .NET 8.0+, .NET Standard 2.0, .NET Framework 4.7.2+ | **Yes** |
| `Microsoft.Extensions.AI` | **10.4.1** | Stable | .NET 8.0+, .NET Standard 2.0, .NET Framework 4.6.2+ | **Yes** |
| `Microsoft.Extensions.AI.OpenAI` | **10.4.1** | Stable | .NET 8.0+, .NET Standard 2.0, .NET Framework 4.6.2+ | **Yes** |
| `Azure.AI.OpenAI` | **2.1.0** | Stable (newer prerelease available) | .NET Standard 2.0 | **Yes** |
| `Azure.Identity` | **1.20.0** | Stable | .NET 8.0+, .NET Standard 2.0 | **Yes** |

### Compatibility Notes

- All Agent Framework packages (`Microsoft.Agents.AI.*`) target .NET 8.0 and .NET Standard 2.0 minimum, which means they run on .NET 10 natively.
- `Microsoft.Extensions.AI` and `Microsoft.Extensions.AI.OpenAI` are now at version **10.4.1** (stable release, not 9.x as previously documented).
- `Azure.AI.OpenAI` stable is 2.1.0 (December 2024). A newer prerelease version also exists.
- `Azure.Identity` is at 1.20.0 (very recent, actively maintained, 1.5B total downloads).

### Correction to Existing Research

The existing research document at `.copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md` lists package versions as:
```xml
<PackageReference Include="Microsoft.Extensions.AI" Version="9.*" />
<PackageReference Include="Microsoft.Extensions.AI.OpenAI" Version="9.*" />
<PackageReference Include="Azure.AI.OpenAI" Version="2.*" />
<PackageReference Include="Azure.Identity" Version="1.*" />
```

**Corrected versions should be:**
```xml
<PackageReference Include="Microsoft.Extensions.AI" Version="10.4.1" />
<PackageReference Include="Microsoft.Extensions.AI.OpenAI" Version="10.4.1" />
<PackageReference Include="Azure.AI.OpenAI" Version="2.1.0" />
<PackageReference Include="Azure.Identity" Version="1.20.0" />
```

### Evidence

- Source: NuGet.org package pages (fetched April 1, 2026)
  - https://www.nuget.org/packages/Microsoft.Agents.AI
  - https://www.nuget.org/packages/Microsoft.Agents.AI.Abstractions
  - https://www.nuget.org/packages/Microsoft.Agents.AI.OpenAI
  - https://www.nuget.org/packages/Microsoft.Extensions.AI
  - https://www.nuget.org/packages/Microsoft.Extensions.AI.OpenAI
  - https://www.nuget.org/packages/Azure.AI.OpenAI
  - https://www.nuget.org/packages/Azure.Identity

---

## Topic 2: `AsAIAgent()` Extension Method

### Findings

**`AsAIAgent()` is an extension method on `ChatClient` (from the OpenAI SDK), NOT on `IChatClient`.**

#### Source Location

File: `dotnet/src/Microsoft.Agents.AI.OpenAI/Extensions/OpenAIChatClientExtensions.cs`
Repository: https://github.com/microsoft/agent-framework

#### Namespace

```csharp
namespace OpenAI.Chat;
```

The extension is declared in the `OpenAI.Chat` namespace so it appears directly on `ChatClient` instances without additional using statements (beyond `using Microsoft.Agents.AI;` and `using Microsoft.Extensions.AI;`).

#### Class

```csharp
public static class OpenAIChatClientExtensions
```

#### Full Signature (Primary Overload)

```csharp
public static ChatClientAgent AsAIAgent(
    this ChatClient client,
    string? instructions = null,
    string? name = null,
    string? description = null,
    IList<AITool>? tools = null,
    Func<IChatClient, IChatClient>? clientFactory = null,
    ILoggerFactory? loggerFactory = null,
    IServiceProvider? services = null)
```

#### Secondary Overload (Options-based)

```csharp
public static ChatClientAgent AsAIAgent(
    this ChatClient client,
    ChatClientAgentOptions options,
    Func<IChatClient, IChatClient>? clientFactory = null,
    ILoggerFactory? loggerFactory = null,
    IServiceProvider? services = null)
```

#### Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `client` | `ChatClient` (this) | required | OpenAI ChatClient to use |
| `instructions` | `string?` | `null` | System instructions for agent behavior |
| `name` | `string?` | `null` | Agent name for identification |
| `description` | `string?` | `null` | Agent capabilities/purpose description |
| `tools` | `IList<AITool>?` | `null` | Collection of AI tools (e.g., `AIFunctionFactory.Create()` results) |
| `clientFactory` | `Func<IChatClient, IChatClient>?` | `null` | Customize the underlying IChatClient |
| `loggerFactory` | `ILoggerFactory?` | `null` | Logger factory for agent logging |
| `services` | `IServiceProvider?` | `null` | Service provider for resolving services in AIFunction invocations |

#### Return Type

Returns `ChatClientAgent` (which inherits from `AIAgent` base class).

#### Internal Implementation

```csharp
// Internally converts ChatClient → IChatClient via .AsIChatClient(), then wraps in ChatClientAgent
var chatClient = client.AsIChatClient();
if (clientFactory is not null) { chatClient = clientFactory(chatClient); }
return new ChatClientAgent(chatClient, options, loggerFactory, services);
```

#### For IChatClient Usage (Not AsAIAgent)

If you have an `IChatClient` instead of a `ChatClient`, construct the agent directly:
```csharp
var agent = new ChatClientAgent(chatClient, instructions: "You are a helpful assistant");
```

This was confirmed in the Agents overview docs: "To create one of these agents, simply construct a `ChatClientAgent` using the `IChatClient` implementation of your choice."

#### Historical Note

The method was previously named `CreateAIAgent`/`GetAIAgent` and was renamed to `AsAIAgent` in PR #3222 (about 3 months ago from April 2026).

### Correction to Existing Research

The existing research document states `AsAIAgent()` works on "ChatClient/IChatClient." **This is incorrect.** `AsAIAgent()` is ONLY on `ChatClient` (from the OpenAI SDK). For `IChatClient`, use `new ChatClientAgent(chatClient, ...)` directly.

### Evidence

- Source: Raw source file from GitHub (https://raw.githubusercontent.com/microsoft/agent-framework/main/dotnet/src/Microsoft.Agents.AI.OpenAI/Extensions/OpenAIChatClientExtensions.cs)
- Source: Microsoft Learn docs
  - https://learn.microsoft.com/en-us/agent-framework/get-started/your-first-agent
  - https://learn.microsoft.com/en-us/agent-framework/agents/tools/function-tools
  - https://learn.microsoft.com/en-us/agent-framework/agents/

---

## Topic 3: `AIFunctionFactory.Create()` Usage

### Findings

#### Namespace

```csharp
namespace Microsoft.Extensions.AI;
```

#### Assembly and Package

- Assembly: `Microsoft.Extensions.AI.Abstractions.dll`
- Package: `Microsoft.Extensions.AI.Abstractions` (v10.4.0 / v10.4.1)
- Source: [GitHub dotnet/extensions](https://github.com/dotnet/extensions/blob/main/src/Libraries/Microsoft.Extensions.AI.Abstractions/Functions/AIFunctionFactory.cs)

#### Create() Overloads

| Overload | Description |
|----------|-------------|
| `Create(Delegate, AIFunctionFactoryOptions?)` | Create from a delegate (most common; pass static method) |
| `Create(Delegate, String, String, JsonSerializerOptions?)` | Create with explicit name and description |
| `Create(MethodInfo, Func<AIFunctionArguments, Object>, AIFunctionFactoryOptions?)` | Create from MethodInfo with instance factory |
| `Create(MethodInfo, Object?, AIFunctionFactoryOptions?)` | Create from MethodInfo with optional target instance |
| `Create(MethodInfo, Object?, String, String, JsonSerializerOptions?)` | Create from MethodInfo with name/description |

#### Return Type

Returns `AIFunction` (which inherits from `AITool`).

#### Description Attributes

Uses `System.ComponentModel.DescriptionAttribute` on methods and parameters:

```csharp
using System.ComponentModel;

[Description("Get the weather for a given location.")]
static string GetWeather([Description("The location to get the weather for.")] string location)
    => $"The weather in {location} is cloudy with a high of 15°C.";
```

#### Supported Return Types

Any return type is supported — the framework serializes the result to JSON via `System.Text.Json`. Common patterns:
- `string` — text results
- `int`, `double`, etc. — numeric results
- Complex objects — serialized to JSON automatically
- `List<object>`, arrays — collections
- `Task<T>` / `ValueTask<T>` — async functions
- `void` / `Task` — no return value

#### Usage Pattern (From Official Docs)

```csharp
using Microsoft.Extensions.AI;

// Create function tools from static methods
AIAgent agent = chatClient.AsAIAgent(
    instructions: "You are a helpful assistant.",
    tools: [AIFunctionFactory.Create(GetWeather)]);
```

#### Applies To

- .NET 8, 9, 10, 11 (package-provided)
- .NET Framework 4.6.2+ (package-provided)
- .NET Standard 2.0 (package-provided)

### Evidence

- Source: Microsoft Learn API docs (https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.aifunctionfactory?view=net-10.0-pp)
- Source: Microsoft Learn Agent Framework docs (https://learn.microsoft.com/en-us/agent-framework/agents/tools/function-tools)
- Source: Microsoft Learn Get Started + Add Tools (https://learn.microsoft.com/en-us/agent-framework/get-started/add-tools)
- Source: NuGet Microsoft.Extensions.AI.OpenAI package examples (https://www.nuget.org/packages/Microsoft.Extensions.AI.OpenAI)

---

## Topic 4: Agent Framework DI Registration

### Findings

**`AddAIAgent()` is an extension method on `IHostApplicationBuilder` (which `WebApplicationBuilder` implements).** It is NOT `builder.Services.AddAIAgent()` — it's `builder.AddAIAgent()`.

#### Source Location

File: `dotnet/src/Microsoft.Agents.AI.Hosting/HostApplicationBuilderAgentExtensions.cs`
Repository: https://github.com/microsoft/agent-framework

#### Namespace

```csharp
namespace Microsoft.Agents.AI.Hosting;
```

#### Package

`Microsoft.Agents.AI.Hosting` (NuGet)

#### Class

```csharp
public static class HostApplicationBuilderAgentExtensions
```

#### Overloads

| Overload | Signature |
|----------|-----------|
| Basic | `AddAIAgent(this IHostApplicationBuilder builder, string name, string? instructions, ServiceLifetime lifetime = Singleton)` |
| With explicit `IChatClient` | `AddAIAgent(this IHostApplicationBuilder builder, string name, string? instructions, IChatClient chatClient, ServiceLifetime lifetime = Singleton)` |
| With description + keyed service | `AddAIAgent(this IHostApplicationBuilder builder, string name, string? instructions, string? description, object? chatClientServiceKey, ServiceLifetime lifetime = Singleton)` |
| With keyed service | `AddAIAgent(this IHostApplicationBuilder builder, string name, string? instructions, object? chatClientServiceKey, ServiceLifetime lifetime = Singleton)` |
| With factory delegate | `AddAIAgent(this IHostApplicationBuilder builder, string name, Func<IServiceProvider, string, AIAgent> createAgentDelegate, ServiceLifetime lifetime = Singleton)` |

#### Return Type

Returns `IHostedAgentBuilder` (for further fluent configuration).

#### Default Lifetime

All overloads default to `ServiceLifetime.Singleton`.

#### Usage Pattern (From Official A2A Integration Docs)

```csharp
using Microsoft.Agents.AI.Hosting;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

// Register the chat client in DI
IChatClient chatClient = new AzureOpenAIClient(
        new Uri(endpoint),
        new DefaultAzureCredential())
    .GetChatClient(deploymentName)
    .AsIChatClient();
builder.Services.AddSingleton(chatClient);

// Register an agent using the DI-registered IChatClient
var pirateAgent = builder.AddAIAgent("pirate", instructions: "You are a pirate. Speak like a pirate.");

var app = builder.Build();

// Use the agent with protocol hosting
app.MapA2A(pirateAgent, path: "/a2a/pirate", agentCard: new() { ... });
```

#### Multiple Agents

```csharp
var mathAgent = builder.AddAIAgent("math", instructions: "You are a math expert.");
var scienceAgent = builder.AddAIAgent("science", instructions: "You are a science expert.");
```

#### Alternative: Manual Registration (Without Hosting Package)

For scenarios without the hosting integration, manually creating and registering the agent works:

```csharp
AIAgent agent = chatClient.AsAIAgent(
    instructions: "...",
    name: "UIAgent",
    tools: [AIFunctionFactory.Create(GetBookingForm)]);

builder.Services.AddSingleton(agent);
```

This bypasses the hosting infrastructure but works for simple REST endpoint scenarios where `MapA2A`/`MapAGUI` are not needed.

### Correction to Existing Research

The existing research document mentions `builder.AddAIAgent()` in passing but does not clarify:
1. It's from the `Microsoft.Agents.AI.Hosting` package and namespace.
2. It extends `IHostApplicationBuilder`, not `IServiceCollection`.
3. Internally it calls `builder.Services.AddAIAgent(...)` (which is a separate extension on `IServiceCollection` in `AgentHostingServiceCollectionExtensions`).
4. It returns `IHostedAgentBuilder`, not the agent directly — for protocol hosting (A2A/AG-UI).
5. For simple REST endpoint scenarios where you create the agent manually, `builder.Services.AddSingleton(agent)` is valid.

### Evidence

- Source: Raw source file from GitHub (https://raw.githubusercontent.com/microsoft/agent-framework/main/dotnet/src/Microsoft.Agents.AI.Hosting/HostApplicationBuilderAgentExtensions.cs)
- Source: Microsoft Learn A2A Integration docs (https://learn.microsoft.com/en-us/agent-framework/integrations/a2a)
- Source: GitHub directory listing (https://github.com/microsoft/agent-framework/tree/main/dotnet/src/Microsoft.Agents.AI.Hosting)

---

## Corrections to Existing Research Document

The following corrections apply to `.copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md`:

### 1. Package Version Corrections

| Item | Existing Value | Corrected Value |
|------|---------------|----------------|
| `Microsoft.Extensions.AI` version | `9.*` | `10.4.1` (stable) |
| `Microsoft.Extensions.AI.OpenAI` version | `9.*` | `10.4.1` (stable) |
| `Azure.AI.OpenAI` version | `2.*` | `2.1.0` (stable, newer prerelease exists) |
| `Azure.Identity` version | `1.*` | `1.20.0` (stable) |

### 2. `AsAIAgent()` Scope Correction

| Aspect | Existing Claim | Correction |
|--------|---------------|------------|
| Extends | "`ChatClient`/`IChatClient`" | **Only `ChatClient`** (from OpenAI SDK). For `IChatClient`, use `new ChatClientAgent(chatClient, ...)` directly. |
| Return type | Implied `AIAgent` | Returns `ChatClientAgent` (inherits from `AIAgent`) |
| Full parameters | `instructions`, `name`, `tools` shown | Also accepts: `description`, `clientFactory`, `loggerFactory`, `services` |
| Namespace | `Microsoft.Agents.AI` implied | Declared in `OpenAI.Chat` namespace |

### 3. DI Registration Correction

| Aspect | Existing Claim | Correction |
|--------|---------------|------------|
| Method | `builder.AddAIAgent()` referenced | Correct, but needs `Microsoft.Agents.AI.Hosting` package and `using Microsoft.Agents.AI.Hosting;` |
| Alternative | `builder.Services.AddSingleton(agent)` | Valid for manual agent creation, but for hosting (A2A/AG-UI), use `builder.AddAIAgent()` |
| Return type | Not specified | Returns `IHostedAgentBuilder`, not the agent itself |

### 4. Required Using Statements

The existing code examples need these using statements:

```csharp
using Microsoft.Agents.AI;           // AIAgent, AgentResponse, RunAsync
using Microsoft.Agents.AI.Hosting;    // builder.AddAIAgent() (if using hosting)
using Microsoft.Extensions.AI;        // AIFunctionFactory, IChatClient, AITool
using Azure.AI.OpenAI;                // AzureOpenAIClient
using Azure.Identity;                 // DefaultAzureCredential, AzureCliCredential
using OpenAI.Chat;                    // ChatClient (AsAIAgent lives here)
```

---

## Research Status

**Complete.** All four research topics have been answered with verified evidence from NuGet.org, Microsoft Learn documentation, and GitHub source code.

## Recommended Next Research

- [ ] Verify `Microsoft.Agents.AI.Hosting` package version and NuGet availability (it may be included transitively via `Microsoft.Agents.AI.Hosting.A2A.AspNetCore`)
- [ ] Check if `builder.AddAIAgent()` registers tools — the overloads accept `instructions` and `name` but not `tools` directly; tools may need to be added via `IHostedAgentBuilder` fluent API or via the factory delegate overload
- [ ] Verify `AgentResponse.Text` property exists and works as documented — or if it's `response.ToString()` / `response.Messages`
- [ ] Check the `ChatClientAgentOptions` class for full list of configurable options beyond what `AsAIAgent()` exposes
- [ ] Investigate `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore` as the AG-UI hosting package (NuGet availability)
