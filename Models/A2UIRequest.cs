namespace A2UISampe.Models;

// POST /api/a2ui — prompt the agent for UI generation
public record A2UIPromptRequest(string Prompt, string? SurfaceId = null);

// POST /api/a2ui/action — send a user action back to the agent
public record A2UIActionRequest(
    string SurfaceId,
    string ActionName,
    string SourceComponentId,
    Dictionary<string, object>? Context = null);

// Response wrapper
public record A2UIResponse(List<A2UIMessage> Messages, string? AgentMessage = null);
