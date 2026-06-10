namespace AIGame.AiService.Configuration;

public class RetryConfig
{
    public int MaxRetries { get; init; } = 3;
    public int BaseDelayMs { get; init; } = 1000;
    public int MaxDelayMs { get; init; } = 10000;
}
