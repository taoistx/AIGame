using AIGame.AiService.Abstractions;
using AIGame.AiService.Configuration;
using AIGame.AiService.Models;
using AIGame.AiService.Prompting;

namespace AIGame.AiService.Pipeline;

public class AiService : IAiService
{
    private readonly IReadOnlyDictionary<string, IAiProvider> _providers;
    private readonly AiConfig _config;
    private readonly RetryHandler _retryHandler;
    private readonly RateLimiter _rateLimiter;
    private readonly IPromptAssembler _assembler;

    public AiService(
        IReadOnlyDictionary<string, IAiProvider> providers,
        AiConfig config,
        RetryHandler retryHandler,
        RateLimiter rateLimiter,
        IPromptAssembler assembler)
    {
        _providers = providers;
        _config = config;
        _retryHandler = retryHandler;
        _rateLimiter = rateLimiter;
        _assembler = assembler;
    }

    public async Task<AiResponse> SendAsync(AiRequest request, CancellationToken ct = default)
    {
        var providerName = request.ProviderName ?? _config.DefaultProvider;
        var provider = ResolveProvider(providerName);
        var mergedRequest = MergeParameters(request, providerName);

        var startTime = DateTime.UtcNow;

        try
        {
            await _rateLimiter.WaitAsync(ct).ConfigureAwait(false);

            var response = await _retryHandler.ExecuteAsync(
                innerCt => provider.SendAsync(mergedRequest, innerCt),
                ct).ConfigureAwait(false);

            return response with { Duration = DateTime.UtcNow - startTime };
        }
        catch (AiException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AiException($"Unexpected error calling AI provider '{providerName}': {ex.Message}", ex);
        }
    }

    public async Task<AiResponse> SendPromptAsync(
        PromptTemplate template,
        PromptContext context,
        CancellationToken ct = default)
    {
        var request = _assembler.Assemble(template, context);
        return await SendAsync(request, ct).ConfigureAwait(false);
    }

    private IAiProvider ResolveProvider(string name)
    {
        if (!_providers.TryGetValue(name, out var provider))
            throw new ArgumentException($"Unknown AI provider '{name}'. Available: {string.Join(", ", _providers.Keys)}");
        return provider;
    }

    private AiRequest MergeParameters(AiRequest request, string providerName)
    {
        if (!_config.Providers.TryGetValue(providerName, out var providerConfig))
            return request;

        var mergedParams = new RequestParameters
        {
            Temperature = request.Parameters.Temperature != 0.7
                ? request.Parameters.Temperature
                : providerConfig.DefaultParameters.Temperature,
            MaxTokens = request.Parameters.MaxTokens != 200
                ? request.Parameters.MaxTokens
                : providerConfig.DefaultParameters.MaxTokens,
            TopP = request.Parameters.TopP != 1.0
                ? request.Parameters.TopP
                : providerConfig.DefaultParameters.TopP
        };

        return request with
        {
            Parameters = mergedParams,
            ModelOverride = request.ModelOverride ?? providerConfig.Model
        };
    }
}
