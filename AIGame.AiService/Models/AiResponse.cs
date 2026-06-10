namespace AIGame.AiService.Models;

public record AiResponse
{
    public string Text { get; init; } = string.Empty;
    public string? FinishReason { get; init; }
    public int? PromptTokens { get; init; }
    public int? CompletionTokens { get; init; }
    public TimeSpan Duration { get; init; }
    public string Provider { get; init; } = string.Empty;
    public string? Model { get; init; }
    public bool Success { get; init; } = true;
    public string? ErrorMessage { get; init; }

    public static AiResponse Failure(string provider, string error) => new()
    {
        Success = false,
        ErrorMessage = error,
        Provider = provider
    };
}
