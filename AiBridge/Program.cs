using AIGame.AiService.Configuration;
using AIGame.AiService.Models;
using AIGame.AiService.Providers;

var text = string.Empty;
var configPath = string.Empty;
var providerName = "deepseek";

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--text" when i + 1 < args.Length:
            text = args[++i];
            break;
        case "--config" when i + 1 < args.Length:
            configPath = args[++i];
            break;
        case "--provider" when i + 1 < args.Length:
            providerName = args[++i];
            break;
    }
}

if (string.IsNullOrEmpty(text))
{
    Console.Error.WriteLine("Usage: AiBridge --text \"prompt\" [--config path] [--provider name]");
    return 1;
}

// 定位配置文件
if (string.IsNullOrEmpty(configPath))
{
    var baseDir = AppDomain.CurrentDomain.BaseDirectory;
    configPath = Path.Combine(baseDir, "..", "..", "..", "..", "config", "ai_settings.example.json");
    configPath = Path.GetFullPath(configPath);
}

if (!File.Exists(configPath))
{
    Console.Error.WriteLine($"Config not found: {configPath}");
    return 1;
}

// 加载配置
var config = new ConfigLoader().LoadConfig(configPath);

if (!config.Providers.TryGetValue(providerName, out var providerConfig))
{
    Console.Error.WriteLine($"Provider '{providerName}' not found.");
    return 1;
}

if (string.IsNullOrEmpty(providerConfig.ApiKey) || providerConfig.ApiKey.Contains("${"))
{
    Console.Error.WriteLine($"API key for '{providerName}' not configured.");
    return 1;
}

// 调用 AI
using var httpClient = new HttpClient();
var provider = new OpenAiProvider(httpClient, providerConfig);

var request = new AiRequest
{
    ProviderName = providerName,
    ModelOverride = providerConfig.Model,
    Messages =
    {
        new ChatMessage { Role = ChatRole.User, Content = text }
    },
    Parameters = new RequestParameters { Temperature = 0.7, MaxTokens = 500 }
};

try
{
    var response = await provider.SendAsync(request);
    if (response.Success)
    {
        Console.WriteLine(response.Text);
        return 0;
    }
    else
    {
        Console.Error.WriteLine($"AI error: {response.ErrorMessage}");
        return 1;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}
