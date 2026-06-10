using System.Text.Json.Serialization;

namespace AIGame.AiService.Prompting;

public class PromptTemplate
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("system_prompt")]
    public string SystemPrompt { get; init; } = string.Empty;

    [JsonPropertyName("user_prompt_template")]
    public string UserPromptTemplate { get; init; } = string.Empty;

    [JsonPropertyName("variables")]
    public List<TemplateVariable> Variables { get; init; } = new();

    /// <summary>
    /// How many recent conversation exchanges to inject before the user message.
    /// Set to 0 to disable conversation history injection.
    /// </summary>
    [JsonPropertyName("max_history_turns")]
    public int MaxHistoryTurns { get; init; } = 5;
}

public class TemplateVariable
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; init; } = string.Empty;

    [JsonPropertyName("path")]
    public string Path { get; init; } = string.Empty;
}
