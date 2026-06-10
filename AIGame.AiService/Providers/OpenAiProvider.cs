using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AIGame.AiService.Abstractions;
using AIGame.AiService.Configuration;
using AIGame.AiService.Models;
using AIGame.AiService.Pipeline;

namespace AIGame.AiService.Providers;

public class OpenAiProvider : IAiProvider
{
    private readonly HttpClient _httpClient;
    private readonly ProviderConfig _config;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ProviderName => "openai";

    public OpenAiProvider(HttpClient httpClient, ProviderConfig config)
    {
        _httpClient = httpClient;
        _config = config;
    }

    public async Task<AiResponse> SendAsync(AiRequest request, CancellationToken ct = default)
    {
        var body = BuildRequestBody(request);
        var requestUrl = $"{_config.BaseUrl.TrimEnd('/')}/chat/completions";

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, requestUrl);
        httpRequest.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _config.ApiKey);
        httpRequest.Content = JsonContent.Create(body, options: JsonOptions);

        using var httpResponse = await _httpClient
            .SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, ct)
            .ConfigureAwait(false);

        var responseJson = await httpResponse.Content
            .ReadAsStringAsync(ct)
            .ConfigureAwait(false);

        if (!httpResponse.IsSuccessStatusCode)
            throw MapHttpError((int)httpResponse.StatusCode, responseJson, ProviderName);

        var response = JsonSerializer.Deserialize<OpenAiChatResponse>(responseJson, JsonOptions)
            ?? throw new AiException("Failed to parse OpenAI response.");

        var choice = response.Choices?.FirstOrDefault();
        return new AiResponse
        {
            Text = choice?.Message?.Content?.Trim() ?? string.Empty,
            FinishReason = choice?.FinishReason,
            PromptTokens = response.Usage?.PromptTokens,
            CompletionTokens = response.Usage?.CompletionTokens,
            Provider = ProviderName,
            Model = response.Model ?? request.ModelOverride,
            Success = true
        };
    }

    private OpenAiChatRequest BuildRequestBody(AiRequest request)
    {
        var messages = new List<OpenAiMessage>();

        // Insert system prompt
        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
        {
            messages.Add(new OpenAiMessage
            {
                Role = "system",
                Content = request.SystemPrompt
            });
        }

        // Add remaining messages
        foreach (var msg in request.Messages)
        {
            messages.Add(new OpenAiMessage
            {
                Role = msg.Role switch
                {
                    ChatRole.System => "system",
                    ChatRole.User => "user",
                    ChatRole.Assistant => "assistant",
                    _ => "user"
                },
                Content = msg.Content,
                Name = msg.Name
            });
        }

        return new OpenAiChatRequest
        {
            Model = request.ModelOverride ?? _config.Model,
            Messages = messages,
            Temperature = request.Parameters.Temperature,
            MaxTokens = request.Parameters.MaxTokens,
            TopP = request.Parameters.TopP
        };
    }

    internal static AiException MapHttpError(int statusCode, string responseBody, string provider)
    {
        return statusCode switch
        {
            400 => new AiInvalidRequestException($"Bad request to {provider}: {responseBody}"),
            401 or 403 => new AiAuthenticationException($"Authentication failed for {provider}: {responseBody}"),
            429 => new AiRateLimitException($"Rate limited by {provider}: {responseBody}"),
            >= 500 and < 600 => new AiServerException($"Server error from {provider}: {responseBody}", statusCode),
            _ => new AiException($"HTTP {statusCode} from {provider}: {responseBody}")
        };
    }

    // === OpenAI request/response DTOs ===

    internal class OpenAiChatRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("messages")]
        public List<OpenAiMessage> Messages { get; set; } = new();

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.7;

        [JsonPropertyName("max_tokens")]
        public int MaxTokens { get; set; } = 200;

        [JsonPropertyName("top_p")]
        public double TopP { get; set; } = 1.0;
    }

    internal class OpenAiMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    internal class OpenAiChatResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("model")]
        public string? Model { get; set; }

        [JsonPropertyName("choices")]
        public List<OpenAiChoice>? Choices { get; set; }

        [JsonPropertyName("usage")]
        public OpenAiUsage? Usage { get; set; }
    }

    internal class OpenAiChoice
    {
        [JsonPropertyName("message")]
        public OpenAiResponseMessage? Message { get; set; }

        [JsonPropertyName("finish_reason")]
        public string? FinishReason { get; set; }
    }

    internal class OpenAiResponseMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }

    internal class OpenAiUsage
    {
        [JsonPropertyName("prompt_tokens")]
        public int? PromptTokens { get; set; }

        [JsonPropertyName("completion_tokens")]
        public int? CompletionTokens { get; set; }
    }
}
