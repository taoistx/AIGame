namespace AIGame.AiService.Configuration;

public class RateLimitConfig
{
    public int MaxRequestsPerMinute { get; init; } = 60;
}
