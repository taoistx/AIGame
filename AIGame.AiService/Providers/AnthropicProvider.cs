using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AIGame.AiService.Abstractions;
using AIGame.AiService.Configuration;
using AIGame.AiService.Models;
using AIGame.AiService.Pipeline;

namespace AIGame.AiService.Providers;

public class AnthropicProvider : IAiProvider
{
    private readonly HttpClient _httpClient;
    private readonly ProviderConfig _config;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ProviderName => "anthropic";

    public AnthropicProvider(HttpClient httpClient, ProviderConfig config)
    {
        _httpClient = httpClient;
        _config = config;
    }

    public async Task<AiResponse> SendAsync(AiRequest request, CancellationToken ct = default)
    {
        var body = BuildRequestBody(request);
        var requestUrl = $"{_config.BaseUrl.TrimEnd('/')}/messages";

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, requestUrl);
        httpRequest.Headers.Add("x-api-key", _config.ApiKey);
        httpRequest.Headers.Add("anthropic-version", "2023-06-01");
        httpRequest.Content = JsonContent.Create(body, options: JsonOptions);

        using var httpResponse = await _httpClient
            .SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(false);

        var responseJson = await httpResponse.Content
            .ReadAsStringAsync(ct)
            .ConfigureAwait(false);

        if (!httpResponse.IsSuccessStatusCode)
            throw OpenAiProvider.MapHttpError((int)httpResponse.StatusCode, responseJson, ProviderName);

        var response = JsonSerializer.Deserialize<AnthropicMessagesResponse>(responseJson, JsonOptions)
            ?? throw new AiException("Failed to parse Anthropic response.");

        var text = response.Content?.FirstOrDefault()?.Text?.Trim() ?? string.Empty;

        return new AiResponse
        {
            Text = text,
            FinishReason = response.StopReason,
            PromptTokens = response.Usage?.InputTokens,
            CompletionTokens = response.Usage?.OutputTokens,
            Provider = ProviderName,
            Model = response.Model ?? request.ModelOverride,
            Success = true
        };
    }

    private AnthropicRequest BuildRequestBody(AiRequest request)
    {
        var messages = new List<AnthropicMessage>();

        foreach (var msg in request.Messages)
        {
            if (msg.Role == ChatRole.System)
                continue; // System prompt is handled separately in Anthropic

            messages.Add(new AnthropicMessage
            {
                Role = msg.Role switch
                {
                    ChatRole.User => "user",
                    ChatRole.Assistant => "assistant",
                    _ => "user"
                },
                Content = msg.Content
            });
        }

        return new AnthropicRequest
        {
            Model = request.ModelOverride ?? _config.Model,
            System = request.SystemPrompt,
            Messages = messages,
            MaxTokens = request.Parameters.MaxTokens,
            Temperature = request.Parameters.Temperature,
            TopP = request.Parameters.TopP
        };
    }

    // === Anthropic request/response DTOs ===

    internal class AnthropicRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("system")]
        public string? System { get; set; }

        [JsonPropertyName("messages")]
        public List<AnthropicMessage> Messages { get; set; } = new();

        [JsonPropertyName("max_tokens")]
        public int MaxTokens { get; set; } = 200;

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.7;

        [JsonPropertyName("top_p")]
        public double TopP { get; set; } = 1.0;
    }

    internal class AnthropicMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

    internal class AnthropicMessagesResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("model")]
        public string? Model { get; set; }

        [JsonPropertyName("content")]
        public List<AnthropicContentBlock>? Content { get; set; }

        [JsonPropertyName("stop_reason")]
        public string? StopReason { get; set; }

        [JsonPropertyName("usage")]
        public AnthropicUsage? Usage { get; set; }
    }

    internal class AnthropicContentBlock
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }

    internal class AnthropicUsage
    {
        [JsonPropertyName("input_tokens")]
        public int? InputTokens { get; set; }

        [JsonPropertyName("output_tokens")]
        public int? OutputTokens { get; set; }
    }
}
