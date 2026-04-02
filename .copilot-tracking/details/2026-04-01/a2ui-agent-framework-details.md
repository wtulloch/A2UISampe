<!-- markdownlint-disable-file -->
# Implementation Details: A2UI Protocol with Microsoft Agent Framework

## Context Reference

Sources:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md — A2UI protocol spec, Agent Framework APIs, architecture
* .copilot-tracking/research/subagents/2026-04-01/agent-framework-api-verification.md — Corrected package versions, API signatures

## Implementation Phase 1: Project Configuration & NuGet Packages

<!-- parallelizable: false -->

### Step 1.1: Add NuGet package references to A2UISampe.csproj

Add Microsoft Agent Framework, Azure OpenAI, and Microsoft.Extensions.AI packages to the project file.

Files:
* A2UISampe.csproj - Add PackageReference items to existing ItemGroup

Replace the existing `<ItemGroup>` in A2UISampe.csproj with:

```xml
<ItemGroup>
  <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.4" />

  <!-- Microsoft Agent Framework (AI) -->
  <PackageReference Include="Microsoft.Agents.AI" Version="1.0.0-rc5" />
  <PackageReference Include="Microsoft.Agents.AI.OpenAI" Version="1.0.0-rc5" />

  <!-- Azure OpenAI -->
  <PackageReference Include="Azure.AI.OpenAI" Version="2.1.0" />
  <PackageReference Include="Azure.Identity" Version="1.20.0" />

  <!-- Microsoft.Extensions.AI -->
  <PackageReference Include="Microsoft.Extensions.AI" Version="10.4.1" />
  <PackageReference Include="Microsoft.Extensions.AI.OpenAI" Version="10.4.1" />
</ItemGroup>
```

Note: Agent Framework packages are prerelease (1.0.0-rc5). The project may need a NuGet.config or `--prerelease` flag for restore.

Discrepancy references:
* DD-01: Package versions corrected from research doc wildcards to exact verified versions

Success criteria:
* `dotnet restore` completes without errors
* All 7 packages resolve correctly

Context references:
* .copilot-tracking/research/subagents/2026-04-01/agent-framework-api-verification.md (Lines 14-40) - Verified package versions

Dependencies:
* .NET 10 SDK installed
* NuGet.org package source accessible

### Step 1.2: Configure appsettings.json with Azure OpenAI settings

Add Azure OpenAI configuration section to appsettings.json.

Files:
* appsettings.json - Add AzureOpenAI configuration section

Add the following section after `"AllowedHosts": "*"`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "AzureOpenAI": {
    "Endpoint": "",
    "DeploymentName": "gpt-4o-mini"
  }
}
```

The `Endpoint` value will be set via user secrets (Step 1.3) to avoid committing credentials.

Success criteria:
* appsettings.json contains AzureOpenAI section
* Configuration binds correctly at runtime

Context references:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 310-320) - Configuration example

Dependencies:
* None

### Step 1.3: Set Azure OpenAI credentials in user secrets

Use `dotnet user-secrets` to store the Azure OpenAI endpoint. The project already has UserSecretsId `01460791-a4af-4775-b198-3f028fbc2920`.

Files:
* User secrets store (external to workspace)

Run these commands:

```bash
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://<your-resource>.openai.azure.com/"
```

Authentication uses `DefaultAzureCredential` — no API key needed if the user has Azure RBAC `Cognitive Services OpenAI User` role on the resource. Alternatively, for API key auth, store:

```bash
dotnet user-secrets set "AzureOpenAI:ApiKey" "<your-api-key>"
```

Success criteria:
* User secrets contain AzureOpenAI:Endpoint
* Value is accessible via `builder.Configuration["AzureOpenAI:Endpoint"]`

Dependencies:
* Azure OpenAI resource provisioned with a model deployment

## Implementation Phase 2: A2UI Models

<!-- parallelizable: true -->

### Step 2.1: Create strongly-typed A2UI v0.8 message models

Create C# record types representing the A2UI v0.8 message format. These models ensure type-safe construction and correct JSON serialization via `System.Text.Json`.

Files:
* Models/A2UIMessages.cs - New file with A2UI message types

Key types to define:

```csharp
// --- Server-to-client message envelope ---
// Each A2UI batch response is a List<A2UIMessage>

// Surface update — defines or updates the component tree
public record A2UISurfaceUpdate(string SurfaceId, List<A2UIComponentEntry> Components);
public record A2UIComponentEntry(string Id, Dictionary<string, object> Component);

// Data model update — sets data values for bound components
public record A2UIDataModelUpdate(string SurfaceId, List<A2UIDataContent> Contents);
public record A2UIDataContent(string Key, string? ValueString = null, double? ValueNumber = null,
    bool? ValueBool = null, List<A2UIDataContent>? ValueMap = null, List<A2UIDataContent>? ValueList = null);

// Begin rendering — signals that the surface is ready to render
public record A2UIBeginRendering(string SurfaceId, string Root);

// Delete surface — removes a surface
public record A2UIDeleteSurface(string SurfaceId);

// --- Message envelope ---
public record A2UIMessage
{
    public A2UISurfaceUpdate? SurfaceUpdate { get; init; }
    public A2UIDataModelUpdate? DataModelUpdate { get; init; }
    public A2UIBeginRendering? BeginRendering { get; init; }
    public A2UIDeleteSurface? DeleteSurface { get; init; }
}

// --- BoundValue for data binding ---
public record BoundValue(
    string? LiteralString = null,
    double? LiteralNumber = null,
    bool? LiteralBoolean = null,
    string? Path = null);

// --- Component-specific types ---
// These are used within Component dictionaries for type safety during construction

public record ColumnComponent(ChildrenRef Children);
public record RowComponent(ChildrenRef Children);
public record TextComponent(BoundValue Text, string? UsageHint = null);
public record ButtonComponent(string Child, bool Primary = false, ActionRef? Action = null);
public record TextFieldComponent(BoundValue Label, BoundValue Text);
public record DateTimeInputComponent(BoundValue Value, bool EnableDate = false, bool EnableTime = false);
public record CardComponent(string Child);
public record ImageComponent(BoundValue Src, BoundValue? Alt = null);
public record CheckBoxComponent(BoundValue Label, BoundValue Value);
public record SliderComponent(BoundValue Value, double? Min = null, double? Max = null);
public record ListComponent(ChildrenRef Children);
public record ModalComponent(string Child, BoundValue? Title = null);
public record DividerComponent();

// --- Structural types ---
public record ChildrenRef(List<string>? ExplicitList = null, string? Path = null);
public record ActionRef(string Name);
```

Use `System.Text.Json` with `JsonSerializerOptions` configured for camelCase property naming and null value exclusion:

```csharp
public static class A2UISerializer
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
```

Discrepancy references:
* DR-01: A2UI v0.8 has additional component types (Video, AudioPlayer, MultipleChoice, Tabs, Icon) — only most common types are modeled initially

Success criteria:
* All core A2UI v0.8 message types (surfaceUpdate, dataModelUpdate, beginRendering, deleteSurface) have corresponding C# types
* JSON serialization produces camelCase output matching the A2UI specification
* BoundValue supports all four binding modes (literalString, literalNumber, literalBoolean, path)

Context references:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 60-80) - A2UI message format
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 85-100) - Component catalog
* https://a2ui.org/reference/messages/ — Official message reference
* https://a2ui.org/reference/components/ — Official component catalog

Dependencies:
* None (uses only System.Text.Json from the framework)

### Step 2.2: Create REST request/response models

Create request and response types for the A2UI API endpoints.

Files:
* Models/A2UIRequest.cs - New file with endpoint request/response records

```csharp
// POST /api/a2ui — prompt the agent for UI generation
public record A2UIPromptRequest(string Prompt, string? SurfaceId = null);

// POST /api/a2ui/action — send a user action back to the agent
public record A2UIActionRequest(
    string SurfaceId,
    string ActionName,
    string SourceComponentId,
    Dictionary<string, object>? Context = null);

// Response wrapper (optional, for non-A2UI metadata)
public record A2UIResponse(List<A2UIMessage> Messages, string? AgentMessage = null);
```

Success criteria:
* Request models bind correctly from JSON POST bodies
* SurfaceId defaults to "main" when not provided

Context references:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 330-360) - Request/response transport pattern

Dependencies:
* Step 2.1 (A2UIMessage type)

## Implementation Phase 3: A2UI Builder Service

<!-- parallelizable: true -->

### Step 3.1: Create A2UI builder service with fluent component construction

Create a service that simplifies building A2UI component trees. This encapsulates the adjacency list model (flat component list with ID references) behind a fluent API.

Files:
* Services/A2UIBuilderService.cs - New file with builder pattern for A2UI messages

```csharp
public class A2UISurfaceBuilder
{
    private readonly string _surfaceId;
    private readonly List<A2UIComponentEntry> _components = [];
    private readonly List<A2UIDataContent> _dataContents = [];

    public A2UISurfaceBuilder(string surfaceId = "main")
    {
        _surfaceId = surfaceId;
    }

    // Add a component to the flat list
    public A2UISurfaceBuilder AddText(string id, string text, string? usageHint = null)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Text"] = new TextComponent(
                new BoundValue(LiteralString: text),
                UsageHint: usageHint)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddTextField(string id, string label, string dataPath)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["TextField"] = new TextFieldComponent(
                new BoundValue(LiteralString: label),
                new BoundValue(Path: dataPath, LiteralString: ""))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddButton(string id, string label, string actionName, bool primary = false)
    {
        var textId = $"{id}-text";
        AddText(textId, label);
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Button"] = new ButtonComponent(textId, primary, new ActionRef(actionName))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddColumn(string id, List<string> children)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Column"] = new ColumnComponent(new ChildrenRef(ExplicitList: children))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddRow(string id, List<string> children)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Row"] = new RowComponent(new ChildrenRef(ExplicitList: children))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddCard(string id, string childId)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Card"] = new CardComponent(childId)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddDateTimeInput(string id, string dataPath,
        bool enableDate = true, bool enableTime = false)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["DateTimeInput"] = new DateTimeInputComponent(
                new BoundValue(Path: dataPath), enableDate, enableTime)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddCheckBox(string id, string label, string dataPath)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["CheckBox"] = new CheckBoxComponent(
                new BoundValue(LiteralString: label),
                new BoundValue(Path: dataPath))
        }));
        return this;
    }

    public A2UISurfaceBuilder AddImage(string id, string src, string? alt = null)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Image"] = new ImageComponent(
                new BoundValue(LiteralString: src),
                alt != null ? new BoundValue(LiteralString: alt) : null)
        }));
        return this;
    }

    public A2UISurfaceBuilder AddDivider(string id)
    {
        _components.Add(new A2UIComponentEntry(id, new Dictionary<string, object>
        {
            ["Divider"] = new DividerComponent()
        }));
        return this;
    }

    // Set data model values
    public A2UISurfaceBuilder SetData(string key, string value)
    {
        _dataContents.Add(new A2UIDataContent(key, ValueString: value));
        return this;
    }

    public A2UISurfaceBuilder SetDataMap(string key, List<A2UIDataContent> map)
    {
        _dataContents.Add(new A2UIDataContent(key, ValueMap: map));
        return this;
    }

    // Build the A2UI message batch (surfaceUpdate + dataModelUpdate + beginRendering)
    public List<A2UIMessage> Build(string rootId = "root")
    {
        var messages = new List<A2UIMessage>
        {
            new() { SurfaceUpdate = new A2UISurfaceUpdate(_surfaceId, _components) }
        };

        if (_dataContents.Count > 0)
        {
            messages.Add(new() { DataModelUpdate = new A2UIDataModelUpdate(_surfaceId, _dataContents) });
        }

        messages.Add(new() { BeginRendering = new A2UIBeginRendering(_surfaceId, rootId) });

        return messages;
    }
}
```

The builder enforces the correct A2UI message ordering: surfaceUpdate → dataModelUpdate → beginRendering.

Success criteria:
* Builder produces valid A2UI v0.8 message batches
* Components use the flat adjacency list model (IDs reference other IDs, not nested trees)
* Message ordering is surfaceUpdate → dataModelUpdate → beginRendering
* Builder is usable from function tools without additional setup

Context references:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 120-140) - Adjacency list model
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 145-200) - Complete booking form example

Dependencies:
* Step 2.1 (A2UI model types)

## Implementation Phase 4: Agent Function Tools

<!-- parallelizable: false -->

### Step 4.1: Create A2UI generation function tools for the agent

Create static methods annotated with `[Description]` that the Agent Framework registers as function tools. These tools generate deterministic, spec-compliant A2UI output while the LLM handles intent classification.

Files:
* Tools/A2UITools.cs - New file with function tool methods

```csharp
using System.ComponentModel;
using Microsoft.Extensions.AI;

public static class A2UITools
{
    [Description("Generate a form UI with labeled input fields and a submit button. Use when the user needs to fill in information.")]
    public static List<A2UIMessage> GenerateForm(
        [Description("Title displayed at the top of the form")] string title,
        [Description("Comma-separated field names (e.g. 'Name, Email, Phone')")] string fields,
        [Description("Action name triggered when the form is submitted")] string submitAction,
        [Description("Surface ID for the UI (default: main)")] string surfaceId = "main")
    {
        var builder = new A2UISurfaceBuilder(surfaceId);
        var fieldNames = fields.Split(',', StringSplitOptions.TrimAndRemoveEmptyEntries);
        var childIds = new List<string> { "title" };

        builder.AddText("title", title, usageHint: "h2");

        foreach (var field in fieldNames)
        {
            var trimmed = field.Trim();
            var fieldId = trimmed.ToLowerInvariant().Replace(" ", "-");
            childIds.Add(fieldId);
            builder.AddTextField(fieldId, trimmed, $"/form/{fieldId}");
        }

        childIds.Add("submit-btn");
        builder.AddButton("submit-btn", "Submit", submitAction, primary: true);
        builder.AddColumn("root", childIds);

        return builder.Build();
    }

    [Description("Generate a card UI with a title, body text, and optional action buttons. Use for information display with actions.")]
    public static List<A2UIMessage> GenerateCard(
        [Description("Card title")] string title,
        [Description("Card body text content")] string content,
        [Description("Comma-separated button labels (e.g. 'Confirm, Cancel')")] string buttons,
        [Description("Comma-separated action names corresponding to buttons")] string actions,
        [Description("Surface ID for the UI (default: main)")] string surfaceId = "main")
    {
        var builder = new A2UISurfaceBuilder(surfaceId);
        var buttonLabels = buttons.Split(',', StringSplitOptions.TrimAndRemoveEmptyEntries);
        var actionNames = actions.Split(',', StringSplitOptions.TrimAndRemoveEmptyEntries);

        var cardChildIds = new List<string> { "card-title", "card-content", "card-divider", "button-row" };
        builder.AddText("card-title", title, usageHint: "h3");
        builder.AddText("card-content", content);
        builder.AddDivider("card-divider");

        var buttonIds = new List<string>();
        for (int i = 0; i < buttonLabels.Length; i++)
        {
            var btnId = $"btn-{i}";
            var actionName = i < actionNames.Length ? actionNames[i].Trim() : buttonLabels[i].Trim().ToLowerInvariant();
            builder.AddButton(btnId, buttonLabels[i].Trim(), actionName, primary: i == 0);
            buttonIds.Add(btnId);
        }

        builder.AddRow("button-row", buttonIds);
        builder.AddColumn("card-body", cardChildIds);
        builder.AddCard("card", "card-body");
        builder.AddColumn("root", ["card"]);

        return builder.Build();
    }

    [Description("Generate a list UI showing items with titles and descriptions. Use for displaying collections of data.")]
    public static List<A2UIMessage> GenerateList(
        [Description("Title of the list")] string title,
        [Description("Semicolon-separated items in format 'ItemTitle: ItemDescription' (e.g. 'Task 1: Do something; Task 2: Do another')")] string items,
        [Description("Surface ID for the UI (default: main)")] string surfaceId = "main")
    {
        var builder = new A2UISurfaceBuilder(surfaceId);
        var itemEntries = items.Split(';', StringSplitOptions.TrimAndRemoveEmptyEntries);
        var itemCardIds = new List<string>();

        builder.AddText("list-title", title, usageHint: "h2");

        for (int i = 0; i < itemEntries.Length; i++)
        {
            var parts = itemEntries[i].Split(':', 2, StringSplitOptions.TrimAndRemoveEmptyEntries);
            var itemTitle = parts.Length > 0 ? parts[0].Trim() : $"Item {i + 1}";
            var itemDesc = parts.Length > 1 ? parts[1].Trim() : "";

            var titleId = $"item-{i}-title";
            var descId = $"item-{i}-desc";
            var colId = $"item-{i}-col";
            var cardId = $"item-{i}";

            builder.AddText(titleId, itemTitle, usageHint: "subtitle1");
            if (!string.IsNullOrEmpty(itemDesc))
            {
                builder.AddText(descId, itemDesc);
                builder.AddColumn(colId, [titleId, descId]);
            }
            else
            {
                builder.AddColumn(colId, [titleId]);
            }
            builder.AddCard(cardId, colId);
            itemCardIds.Add(cardId);
        }

        builder.AddColumn("list-items", itemCardIds);
        builder.AddColumn("root", ["list-title", "list-items"]);

        return builder.Build();
    }
}
```

The function tools:
1. Accept simple string/primitive parameters that the LLM can easily populate
2. Use the A2UISurfaceBuilder to construct spec-compliant A2UI
3. Return `List<A2UIMessage>` which serializes to valid A2UI JSON
4. Use `[Description]` attributes for LLM tool documentation

Discrepancy references:
* DR-01: Only 3 tool types implemented (form, card, list) — additional tools for other A2UI components are follow-on work

Success criteria:
* Each tool produces valid A2UI v0.8 message arrays
* LLM can select and invoke tools based on user prompts
* Tool return values serialize to correct A2UI JSON structure

Context references:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 230-280) - Function tool pattern
* .copilot-tracking/research/subagents/2026-04-01/agent-framework-api-verification.md (Lines 175-230) - AIFunctionFactory.Create() API

Dependencies:
* Phase 2 completion (A2UI model types)
* Phase 3 completion (A2UISurfaceBuilder)

## Implementation Phase 5: Program.cs — Agent & Routing

<!-- parallelizable: false -->

### Step 5.1: Configure Azure OpenAI client and AI agent in Program.cs

Replace the current minimal Program.cs with full agent configuration. Uses `ChatClient.AsAIAgent()` extension from the `OpenAI.Chat` namespace.

Files:
* Program.cs - Replace contents with agent configuration and endpoint routing

Key implementation:

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

// Read Azure OpenAI configuration
var endpoint = builder.Configuration["AzureOpenAI:Endpoint"]
    ?? throw new InvalidOperationException("AzureOpenAI:Endpoint not configured");
var deploymentName = builder.Configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4o-mini";

// Create Azure OpenAI ChatClient and AI Agent
var chatClient = new AzureOpenAIClient(new Uri(endpoint), new DefaultAzureCredential())
    .GetChatClient(deploymentName);

var agent = chatClient.AsAIAgent(
    name: "UIAgent",
    instructions: """
        You are a UI generation agent. When users describe what interface or information they need,
        use the available tools to generate appropriate A2UI components.
        Always use a tool to generate the UI — never output raw JSON.
        Choose the most appropriate tool based on the user's request:
        - GenerateForm: for data entry, sign-up forms, search inputs
        - GenerateCard: for information display with action buttons
        - GenerateList: for collections, search results, item listings
        """,
    tools:
    [
        AIFunctionFactory.Create(A2UITools.GenerateForm),
        AIFunctionFactory.Create(A2UITools.GenerateCard),
        AIFunctionFactory.Create(A2UITools.GenerateList)
    ]);

builder.Services.AddSingleton<AIAgent>(agent);
```

Note: `AsAIAgent()` returns `ChatClientAgent`. Register as `AIAgent` (the base type) so endpoint DI injection resolves correctly.

Important API notes (from subagent verification):
* `AsAIAgent()` is on `ChatClient` (OpenAI SDK), NOT on `IChatClient`
* Returns `ChatClientAgent` which inherits from `AIAgent`
* `tools` parameter accepts `IList<AITool>` — `AIFunctionFactory.Create()` returns `AIFunction` which inherits from `AITool`
* For API key auth instead of DefaultAzureCredential, use `new AzureOpenAIClient(new Uri(endpoint), new ApiKeyCredential(apiKey))`

Success criteria:
* Agent is created with correct Azure OpenAI configuration
* Three function tools are registered
* Agent is registered in DI as singleton

Context references:
* .copilot-tracking/research/subagents/2026-04-01/agent-framework-api-verification.md (Lines 85-140) - AsAIAgent() signature and parameters
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 205-225) - Agent creation pattern

Dependencies:
* Phase 1 (packages installed)
* Phase 4 (A2UITools class exists)

### Step 5.2: Add POST /api/a2ui endpoint for prompt processing

Add a minimal API endpoint that accepts a prompt, runs the agent, and returns A2UI messages.

Files:
* Program.cs - Add endpoint after app configuration

```csharp
var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
};

app.MapPost("/api/a2ui", async (A2UIPromptRequest request, AIAgent agent) =>
{
    var surfaceId = request.SurfaceId ?? "main";
    var prompt = $"[SurfaceId: {surfaceId}] {request.Prompt}";

    var response = await agent.RunAsync(prompt);

    // The agent's tool calls return A2UI messages as JSON in the response text.
    // Parse the tool result from the response.
    try
    {
        var messages = JsonSerializer.Deserialize<List<A2UIMessage>>(response.Text, jsonOptions);
        return Results.Json(messages, jsonOptions);
    }
    catch (JsonException ex)
    {
        // If the agent returned plain text (no tool call), wrap it in an A2UI text surface.
        // Log for diagnostics — this may indicate AgentResponse.Text doesn't contain tool results as expected (see WI-04).
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("A2UI");
        logger.LogWarning(ex, "Agent response was not valid A2UI JSON. Wrapping as text. Response: {ResponseText}", response.Text);

        var fallback = new A2UISurfaceBuilder(surfaceId)
            .AddText("content", response.Text ?? "No response generated.")
            .AddColumn("root", ["content"])
            .Build();
        return Results.Json(fallback, jsonOptions);
    }
});
```

The endpoint:
1. Receives a prompt from the rendering service
2. Passes it to the AI agent via `RunAsync()`
3. The agent may invoke function tools → returning A2UI JSON
4. Falls back to wrapping plain text in A2UI components if no tool was called

Success criteria:
* POST /api/a2ui accepts JSON with `prompt` and optional `surfaceId`
* Returns JSON array of A2UI messages (surfaceUpdate, dataModelUpdate, beginRendering)
* Handles both tool-call and plain-text agent responses

Context references:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 290-335) - Request/response transport pattern

Dependencies:
* Step 5.1 (agent configured)

### Step 5.3: Add POST /api/a2ui/action endpoint for user actions

Add an endpoint for the rendering service to send user action events back.

Files:
* Program.cs - Add action endpoint

```csharp
app.MapPost("/api/a2ui/action", async (A2UIActionRequest request, AIAgent agent) =>
{
    // Convert the user action into a prompt for the agent
    var actionPrompt = $"User performed action '{request.ActionName}' on component '{request.SourceComponentId}' " +
                       $"in surface '{request.SurfaceId}'.";

    if (request.Context is { Count: > 0 })
    {
        var contextJson = JsonSerializer.Serialize(request.Context, jsonOptions);
        actionPrompt += $" Form data: {contextJson}";
    }

    var response = await agent.RunAsync(actionPrompt);

    try
    {
        var messages = JsonSerializer.Deserialize<List<A2UIMessage>>(response.Text, jsonOptions);
        return Results.Json(messages, jsonOptions);
    }
    catch (JsonException)
    {
        var fallback = new A2UISurfaceBuilder(request.SurfaceId)
            .AddText("content", response.Text ?? "Action processed.")
            .AddColumn("root", ["content"])
            .Build();
        return Results.Json(fallback, jsonOptions);
    }
});
```

Success criteria:
* POST /api/a2ui/action accepts action name, source component ID, surface ID, and context data
* Returns updated A2UI messages reflecting the action result
* Agent receives structured action description as a prompt

Context references:
* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md (Lines 340-365) - User action request format

Dependencies:
* Step 5.1 (agent configured)
* Step 5.2 (JSON options defined)

## Implementation Phase 6: Validation

<!-- parallelizable: false -->

### Step 6.1: Run full project validation

Execute all validation commands for the project:
* `dotnet restore` — verify all NuGet packages resolve (note: prerelease packages require NuGet.org source with `--prerelease` support; if restore fails, add a `NuGet.config` with `<add key="nuget.org" value="https://api.nuget.org/v3/index.json" />` and use `dotnet restore --configfile NuGet.config`)
* `dotnet build` — verify compilation succeeds with no errors

Sample test request (after successful build and `dotnet run`):

```bash
curl -X POST http://localhost:5105/api/a2ui \
  -H "Content-Type: application/json" \
  -d '{"prompt": "Show me a contact form with name, email, and message fields"}'
```

Expected response: JSON array with 3 messages — surfaceUpdate (components array with root Column, title Text, field TextFields, submit Button), dataModelUpdate (empty or with defaults), beginRendering (surfaceId: main, root: root).

### Step 6.2: Fix minor validation issues

Iterate on build errors and warnings. Apply fixes directly when corrections are straightforward and isolated. Common issues:
* Namespace resolution (`using` statements) — ensure `using OpenAI.Chat;` is present for `AsAIAgent()`
* Prerelease package restore — Agent Framework packages are 1.0.0-rc5 prerelease; if `dotnet restore` rejects them, ensure `<RestoreAdditionalProjectSources>https://api.nuget.org/v3/index.json</RestoreAdditionalProjectSources>` is in the csproj or a NuGet.config exists
* Type mismatches in A2UI model serialization — verify `camelCase` JSON output matches A2UI spec field names
* DI resolution — confirm `AIAgent` resolves in endpoint injection (registered as `builder.Services.AddSingleton<AIAgent>(agent)`)

### Step 6.3: Report blocking issues

When validation failures require changes beyond minor fixes:
* Document the issues and affected files
* Provide the user with next steps
* Recommend additional research and planning rather than inline fixes
* Avoid large-scale refactoring within this phase
* Specifically flag if `AgentResponse.Text` does not contain function tool results (see WI-04) — this requires runtime investigation and may need an alternative approach to extract A2UI from the response

## Dependencies

* .NET 10 SDK
* Azure OpenAI resource with deployed model
* Azure CLI or Visual Studio authentication for DefaultAzureCredential

## Success Criteria

* Project builds without errors
* POST /api/a2ui returns valid A2UI v0.8 JSON arrays
* POST /api/a2ui/action processes user actions and returns updated A2UI
* Agent uses Microsoft Agent Framework with function tools for deterministic A2UI generation
