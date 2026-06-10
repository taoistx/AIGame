namespace AIGame.AiService.Models;

public class ChatMessage
{
    public ChatRole Role { get; init; }
    public string Content { get; init; } = string.Empty;
    public string? Name { get; init; }
}
