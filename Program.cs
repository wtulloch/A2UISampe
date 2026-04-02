using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using A2UISampe.Models;
using A2UISampe.Services;
using A2UISampe.Tools;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

// Read Azure OpenAI configuration
var endpoint = builder.Configuration["AZURE_AI_MODEL_ENDPOINT"]
    ?? throw new InvalidOperationException("AZURE_AI_MODEL_ENDPOINT not configured. Set it via: dotnet user-secrets set \"AzureOpenAI:Endpoint\" \"https://<your-resource>.openai.azure.com/\"");
var deploymentName = builder.Configuration["AZURE_AI_MODEL_DEPLOYMENT_NAME"] ?? "gpt-4o-mini";
var tenantId = builder.Configuration["AZURE_TENANT_ID"] ??
               throw new InvalidOperationException("AZURE_TENANT_ID not configured.");

// Create Azure OpenAI ChatClient and AI Agent
var defaultAzureCredential = new DefaultAzureCredential(
    new DefaultAzureCredentialOptions
    {
        TenantId = tenantId, 
        ExcludeInteractiveBrowserCredential = true,
        ExcludeVisualStudioCodeCredential = true,
        ExcludeVisualStudioCredential = true
    }
    );
var chatClient = new AzureOpenAIClient(new Uri(endpoint), defaultAzureCredential)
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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    PropertyNameCaseInsensitive = true
};

// POST /api/a2ui — prompt the agent for UI generation
app.MapPost("/api/a2ui", async (A2UIPromptRequest request, AIAgent agent) =>
{
    var surfaceId = request.SurfaceId ?? "main";
    var prompt = $"[SurfaceId: {surfaceId}] {request.Prompt}";
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("A2UI");

    var response = await agent.RunAsync(prompt);

    if (TryParseA2UIMessages(response.Text, jsonOptions, out var messages) && messages is not null)
    {
        return Results.Json(messages, jsonOptions);
    }

    if (TryExecuteToolCallResponse(response.Text, surfaceId, out var toolMessages) && toolMessages is not null)
    {
        return Results.Json(toolMessages, jsonOptions);
    }

    logger.LogWarning("Agent response was not valid A2UI JSON or a supported tool call. Wrapping as text. Response: {ResponseText}", response.Text);

    var fallback = new A2UISurfaceBuilder(surfaceId)
        .AddText("content", response.Text ?? "No response generated.")
        .AddColumn("root", ["content"])
        .Build();
    return Results.Json(fallback, jsonOptions);
});

// POST /api/a2ui/action — handle user actions from the rendering service
app.MapPost("/api/a2ui/action", async (A2UIActionRequest request, AIAgent agent) =>
{
    var actionPrompt = $"User performed action '{request.ActionName}' on component '{request.SourceComponentId}' " +
                       $"in surface '{request.SurfaceId}'.";
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("A2UI");

    if (request.Context is { Count: > 0 })
    {
        var contextJson = JsonSerializer.Serialize(request.Context, jsonOptions);
        actionPrompt += $" Form data: {contextJson}";
    }

    var response = await agent.RunAsync(actionPrompt);

    if (TryParseA2UIMessages(response.Text, jsonOptions, out var messages) && messages is not null)
    {
        return Results.Json(messages, jsonOptions);
    }

    if (TryExecuteToolCallResponse(response.Text, request.SurfaceId, out var toolMessages) && toolMessages is not null)
    {
        return Results.Json(toolMessages, jsonOptions);
    }

    logger.LogWarning("Action response was not valid A2UI JSON or a supported tool call. Wrapping as text. Response: {ResponseText}", response.Text);

    var fallback = new A2UISurfaceBuilder(request.SurfaceId)
        .AddText("content", response.Text ?? "Action processed.")
        .AddColumn("root", ["content"])
        .Build();
    return Results.Json(fallback, jsonOptions);
});

static bool TryParseA2UIMessages(string? responseText, JsonSerializerOptions options, out List<A2UIMessage>? messages)
{
    messages = null;
    if (string.IsNullOrWhiteSpace(responseText))
    {
        return false;
    }

    try
    {
        messages = JsonSerializer.Deserialize<List<A2UIMessage>>(responseText, options);
        return messages is not null && messages.Count > 0;
    }
    catch (JsonException)
    {
        return false;
    }
}

static bool TryExecuteToolCallResponse(string? responseText, string defaultSurfaceId, out List<A2UIMessage>? messages)
{
    messages = null;
    if (string.IsNullOrWhiteSpace(responseText))
    {
        return false;
    }

    try
    {
        var toolCall = JsonSerializer.Deserialize<ToolCallEnvelope>(responseText);
        if (toolCall?.RecipientName is null)
        {
            return false;
        }

        var functionName = toolCall.RecipientName.Split('.').LastOrDefault();
        var p = toolCall.Parameters;
        switch (functionName)
        {
            case "GenerateForm":
                messages = A2UITools.GenerateForm(
                    title: ReadStringParam(p, "title", "Form"),
                    fields: ReadStringParam(p, "fields", "Name, Email"),
                    submitAction: ReadStringParam(p, "submitAction", "submit"),
                    surfaceId: ReadStringParam(p, "surfaceId", defaultSurfaceId));
                return true;
            case "GenerateCard":
                messages = A2UITools.GenerateCard(
                    title: ReadStringParam(p, "title", "Card"),
                    content: ReadStringParam(p, "content", string.Empty),
                    buttons: ReadStringParam(p, "buttons", "OK"),
                    actions: ReadStringParam(p, "actions", "ok"),
                    surfaceId: ReadStringParam(p, "surfaceId", defaultSurfaceId));
                return true;
            case "GenerateList":
                messages = A2UITools.GenerateList(
                    title: ReadStringParam(p, "title", "List"),
                    items: ReadStringParam(p, "items", string.Empty),
                    surfaceId: ReadStringParam(p, "surfaceId", defaultSurfaceId));
                return true;
            default:
                return false;
        }
    }
    catch (JsonException)
    {
        return false;
    }
}

static string ReadStringParam(JsonElement parameters, string name, string fallback)
{
    if (parameters.ValueKind == JsonValueKind.Object &&
        parameters.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.String)
    {
        return value.GetString() ?? fallback;
    }

    return fallback;
}

app.Run();

file sealed class ToolCallEnvelope
{
    [JsonPropertyName("recipient_name")]
    public string? RecipientName { get; init; }

    [JsonPropertyName("parameters")]
    public JsonElement Parameters { get; init; }
}

