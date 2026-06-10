using AIGame.AiService.Models;

namespace AIGame.AiService.Configuration;

public class ProviderConfig
{
    public string Type { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public string BaseUrl { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public RequestParameters DefaultParameters { get; init; } = new();
}
