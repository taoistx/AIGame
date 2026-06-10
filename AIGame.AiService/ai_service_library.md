---
name: AIGame.AiService - C# AI 服务核心库
description: 纯 C# 类库，支持 OpenAI/Anthropic API 调用，模板化提示词组装，重试/限流管道
type: reference
---

# AIGame.AiService — C# AI 服务核心库

## 一句话概括

一个**纯 C# net8.0 类库**（零外部依赖），通过统一的接口调用远程 AI 大模型（OpenAI 兼容 / Anthropic Claude），支持**模板化提示词组装**、**多 Provider 路由**、**自动重试与限流**。

## 项目位置

`e:\Godot\ai-game\AIGame.AiService\`

## 核心架构

```
IAiService (外观)
  → IPromptAssembler: PromptTemplate + PromptContext → AiRequest
  → IAiProvider (策略): AiRequest → AiResponse
	  ├── OpenAiProvider  — POST /chat/completions
	  └── AnthropicProvider — POST /messages
  → RetryHandler: 指数退避 + 抖动，3 次重试
  → RateLimiter: 令牌桶限流
  → ConfigLoader: JSON + ${ENV_VAR} 环境变量解析
```

## 关键文件

| 文件 | 作用 |
|---|---|
| `Abstractions/IAiService.cs` | 外观接口：`SendAsync(request)` / `SendPromptAsync(template, context)` |
| `Abstractions/IAiProvider.cs` | Provider 策略接口 |
| `Models/AiRequest.cs` | 请求模型：Messages + SystemPrompt + Parameters + ProviderName |
| `Models/AiResponse.cs` | 响应模型：Text + Tokens + Success/ErrorMessage |
| `Prompting/PromptAssembler.cs` | 模板引擎：`{variable}` 替换 → ChatMessage 列表 |
| `Prompting/PromptContext.cs` | 数据包：`Dictionary<string, object?>` 承载 NPC、玩家、世界等上下文 |
| `Providers/OpenAiProvider.cs` | OpenAI 兼容实现（也支持 Ollama/LocalAI/vLLM） |
| `Providers/AnthropicProvider.cs` | Anthropic Claude 实现 |
| `Pipeline/AiService.cs` | 编排：路由 provider → 合并参数 → 限流 → 重试 |
| `Pipeline/RetryHandler.cs` | 指数退避重试（429/5xx 重试，401/400 直接抛） |
| `Configuration/ConfigLoader.cs` | JSON 配置加载 + `${ENV_VAR}` 环境变量解析 |

## 使用方式

```csharp
// 加载配置
var config = new ConfigLoader().LoadConfig("config/ai_settings.json");

// 创建 Provider 和服务
var provider = new OpenAiProvider(httpClient, config.Providers["openai"]);
var aiService = new AiService(
	new Dictionary<string, IAiProvider> { ["openai"] = provider },
	config,
	new RetryHandler(config.Retry),
	new RateLimiter(config.RateLimit),
	new PromptAssembler(new VariableResolver()));

// 方式 A：直接发送请求
var response = await aiService.SendAsync(new AiRequest
{
	Messages = { new ChatMessage { Role = ChatRole.User, Content = "你好" } }
});

// 方式 B：从模板组装
var response = await aiService.SendPromptAsync(template, context);
```

## 设计要点

- **零外部依赖**：仅用 `System.Net.Http` + `System.Text.Json`
- **与引擎无关**：不依赖 Godot/Unity，可被任何 .NET 程序消费
- **三个 Provider 配置**：OpenAI、Anthropic Claude、DeepSeek（通过 OpenAiProvider 兼容）
- **模板系统**：JSON 定义模板，`{variable}` 替换，支持点号路径导航
- **安全**：API 密钥通过 `${ENV_VAR}` 引用，不硬编码
- **数据流**：模板 → PromptAssembler → AiRequest → RateLimiter → RetryHandler → IAiProvider → AiResponse
