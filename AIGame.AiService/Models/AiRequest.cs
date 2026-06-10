namespace AIGame.AiService.Models;

public record AiRequest
{
    public List<ChatMessage> Messages { get; init; } = new();
    public string? SystemPrompt { get; init; }
    public RequestParameters Parameters { get; init; } = new();
    public string? ProviderName { get; init; }
    public string? ModelOverride { get; init; }
    public Dictionary<string, object?> Extras { get; init; } = new();
}
