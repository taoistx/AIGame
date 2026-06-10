using System.Text.Json;
using System.Text.RegularExpressions;
using AIGame.AiService.Abstractions;

namespace AIGame.AiService.Configuration;

public partial class ConfigLoader : IConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    public AiConfig LoadConfig(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return LoadConfigInternal(json);
    }

    public AiConfig LoadConfig(Stream stream)
    {
        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();
        return LoadConfigInternal(json);
    }

    private static AiConfig LoadConfigInternal(string json)
    {
        json = ResolveEnvironmentVariables(json);
        var config = JsonSerializer.Deserialize<AiConfig>(json, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize AI config.");
        return config;
    }

    internal static string ResolveEnvironmentVariables(string json)
    {
        return EnvVarPattern().Replace(json, match =>
        {
            var varName = match.Groups[1].Value;
            return Environment.GetEnvironmentVariable(varName) ?? match.Value;
        });
    }

    [GeneratedRegex(@"\$\{([^}]+)\}")]
    private static partial Regex EnvVarPattern();
}
