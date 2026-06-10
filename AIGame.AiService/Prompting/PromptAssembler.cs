using System.Text;
using System.Text.Json;
using AIGame.AiService.Abstractions;
using AIGame.AiService.Models;

namespace AIGame.AiService.Prompting;

public class PromptAssembler : IPromptAssembler
{
    private readonly VariableResolver _resolver;

    public PromptAssembler(VariableResolver resolver)
    {
        _resolver = resolver;
    }

    public AiRequest Assemble(PromptTemplate template, PromptContext context)
    {
        var resolvedSystemPrompt = ResolveVariables(template.SystemPrompt, template, context);
        var resolvedUserPrompt = ResolveVariables(template.UserPromptTemplate, template, context);

        var messages = new List<ChatMessage>();

        if (!string.IsNullOrWhiteSpace(resolvedSystemPrompt))
        {
            messages.Add(new ChatMessage
            {
                Role = ChatRole.System,
                Content = resolvedSystemPrompt
            });
        }

        // Inject conversation history if available and configured
        var historyMessages = BuildHistoryMessages(template, context);
        if (historyMessages.Count > 0)
            messages.AddRange(historyMessages);

        if (!string.IsNullOrWhiteSpace(resolvedUserPrompt))
        {
            messages.Add(new ChatMessage
            {
                Role = ChatRole.User,
                Content = resolvedUserPrompt
            });
        }

        return new AiRequest
        {
            Messages = messages,
            SystemPrompt = resolvedSystemPrompt
        };
    }

    private string ResolveVariables(string template, PromptTemplate templateDef, PromptContext context)
    {
        if (string.IsNullOrEmpty(template))
            return template;

        string result = template;
        foreach (var variable in templateDef.Variables)
        {
            var dataSource = context.DataSources.GetValueOrDefault(variable.Source);
            var value = _resolver.Resolve(dataSource, variable.Path);
            result = result.Replace($"{{{variable.Name}}}", value);
        }
        return result;
    }

    private List<ChatMessage> BuildHistoryMessages(PromptTemplate template, PromptContext context)
    {
        var messages = new List<ChatMessage>();

        if (template.MaxHistoryTurns <= 0)
            return messages;

        // Look for conversation history in the context
        var historyObj = context.DataSources.GetValueOrDefault("conversation");
        if (historyObj == null)
            return messages;

        // Try to parse as a list of ChatMessage
        if (historyObj is List<ChatMessage> historyList)
        {
            int take = Math.Min(historyList.Count, template.MaxHistoryTurns * 2);
            messages.AddRange(historyList.TakeLast(take));
            return messages;
        }

        // Try to parse as a JSON array
        if (historyObj is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in jsonElement.EnumerateArray())
            {
                var role = item.TryGetProperty("role", out var r) ? r.GetString() : null;
                var content = item.TryGetProperty("content", out var c) ? c.GetString() : null;
                if (role != null && content != null)
                {
                    messages.Add(new ChatMessage
                    {
                        Role = role.ToLowerInvariant() switch
                        {
                            "user" => ChatRole.User,
                            "assistant" => ChatRole.Assistant,
                            _ => ChatRole.User
                        },
                        Content = content
                    });
                }
            }

            int take = Math.Min(messages.Count, template.MaxHistoryTurns * 2);
            return messages.TakeLast(take).ToList();
        }

        return messages;
    }
}
