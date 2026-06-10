using AIGame.AiService.Models;
using AIGame.AiService.Prompting;

namespace AIGame.AiService.Abstractions;

public interface IAiService
{
    /// <summary>Send a pre-built AiRequest directly.</summary>
    Task<AiResponse> SendAsync(AiRequest request, CancellationToken ct = default);

    /// <summary>Assemble from template + context, then send.</summary>
    Task<AiResponse> SendPromptAsync(
        PromptTemplate template,
        PromptContext context,
        CancellationToken ct = default);
}
