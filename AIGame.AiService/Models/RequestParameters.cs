namespace AIGame.AiService.Models;

public class RequestParameters
{
    public double Temperature { get; init; } = 0.7;
    public int MaxTokens { get; init; } = 200;
    public double TopP { get; init; } = 1.0;
}
