using AIGame.AiService.Abstractions;
using AIGame.AiService.Configuration;
using AIGame.AiService.Models;
using AIGame.AiService.Pipeline;
using AIGame.AiService.Prompting;
using AIGame.AiService.Providers;
using System.Text.Json;

// 配置文件路径（指向含有 DeepSeek API Key 的配置文件）
var configPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "config", "ai_settings.example.json");
configPath = Path.GetFullPath(configPath);

Console.WriteLine("=== AI Service Test Console ===");
Console.WriteLine($"Config: {configPath}\n");

// 1. 加载配置
var configLoader = new ConfigLoader();
AiConfig config;
try
{
    config = configLoader.LoadConfig(configPath);
    Console.WriteLine($"✓ Config loaded: default provider = {config.DefaultProvider}");
}
catch (Exception ex)
{
    Console.WriteLine($"✗ Failed to load config: {ex.Message}");
    return;
}

// 2. 创建 Provider
var httpClient = new HttpClient();

// DeepSeek (OpenAI compatible)
var deepseekProvider = new OpenAiProvider(httpClient, config.Providers["deepseek"]);
Console.WriteLine($"  DeepSeek: {config.Providers["deepseek"].BaseUrl} / {config.Providers["deepseek"].Model}");

// 如果有 OpenAI key 也可用
if (config.Providers.TryGetValue("openai", out var openaiCfg) &&
    !string.IsNullOrEmpty(openaiCfg.ApiKey) && !openaiCfg.ApiKey.Contains("${"))
{
    Console.WriteLine($"  OpenAI:   {openaiCfg.BaseUrl} / {openaiCfg.Model}");
}

Console.WriteLine();

// 3. 创建 AiService
var providers = new Dictionary<string, IAiProvider>
{
    ["deepseek"] = deepseekProvider,
};
var retry = new RetryHandler(config.Retry);
var limiter = new RateLimiter(config.RateLimit);
var assembler = new PromptAssembler(new VariableResolver());
var aiService = new AiService(providers, config, retry, limiter, assembler);

// 4. 测试 A：直接发送简单请求
Console.WriteLine("--- Test A: Direct AiRequest ---");
var directResponse = await aiService.SendAsync(new AiRequest
{
    ProviderName = "deepseek",
    Messages =
    {
        new ChatMessage { Role = ChatRole.User, Content = "用一句话介绍你自己。" }
    },
    Parameters = new RequestParameters
    {
        Temperature = 0.7,
        MaxTokens = 100
    }
});

PrintResponse(directResponse);

// 5. 测试 B：从模板组装
Console.WriteLine("\n--- Test B: PromptTemplate + PromptContext ---");

// 创建模板（这个通常从 JSON 文件加载，这里直接构造）
var template = new PromptTemplate
{
    Name = "chat_test",
    SystemPrompt = "你是一个名叫 {npc_name} 的{role}。请用{style}的风格回答。",
    UserPromptTemplate = "玩家说：{player_message}",
    Variables =
    {
        new TemplateVariable { Name = "npc_name", Source = "npc", Path = "name" },
        new TemplateVariable { Name = "role", Source = "npc", Path = "role" },
        new TemplateVariable { Name = "style", Source = "npc", Path = "style" },
        new TemplateVariable { Name = "player_message", Source = "player", Path = "last_message" },
    }
};

var context = new PromptContext();
context.SetSource("npc", new Dictionary<string, object?>
{
    ["name"] = "老王",
    ["role"] = "路边卖茶叶蛋的老大爷",
    ["style"] = "幽默风趣，爱讲冷笑话"
});
context.SetSource("player", new Dictionary<string, object?>
{
    ["last_message"] = "大爷，茶叶蛋怎么卖？"
});

var templateResponse = await aiService.SendPromptAsync(template, context);
PrintResponse(templateResponse);


// 6. 测试 C：与参数覆盖
Console.WriteLine("\n--- Test C: Custom Parameters (temperature=0.1 for deterministic) ---");
var strictResponse = await aiService.SendAsync(new AiRequest
{
    ProviderName = "deepseek",
    Messages =
    {
        new ChatMessage { Role = ChatRole.User, Content = "1+1等于几？只说数字。" }
    },
    Parameters = new RequestParameters
    {
        Temperature = 0.1,
        MaxTokens = 10
    }
});
PrintResponse(strictResponse);


static void PrintResponse(AiResponse response)
{
    if (response.Success)
    {
        Console.WriteLine($"✓ Success");
        Console.WriteLine($"  Provider:  {response.Provider}");
        Console.WriteLine($"  Model:     {response.Model}");
        Console.WriteLine($"  Duration:  {response.Duration.TotalSeconds:F2}s");
        Console.WriteLine($"  Tokens:    ↑{response.PromptTokens} / ↓{response.CompletionTokens}");
        Console.WriteLine($"  Response:  {response.Text}");
    }
    else
    {
        Console.WriteLine($"✗ Failed: {response.ErrorMessage}");
    }
}

Console.WriteLine("\n=== All tests completed ===");
