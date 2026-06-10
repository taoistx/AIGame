using AIGame.AiService.Models;

namespace AIGame.AiService.Abstractions;

public interface IAiProvider
{
    string ProviderName { get; }
    Task<AiResponse> SendAsync(AiRequest request, CancellationToken ct = default);
}
