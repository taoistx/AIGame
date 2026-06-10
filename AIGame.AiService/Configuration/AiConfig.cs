namespace AIGame.AiService.Configuration;

public class AiConfig
{
    public string DefaultProvider { get; init; } = "openai";
    public Dictionary<string, ProviderConfig> Providers { get; init; } = new();
    public RetryConfig Retry { get; init; } = new();
    public int TimeoutMs { get; init; } = 30000;
    public RateLimitConfig? RateLimit { get; init; }
}
