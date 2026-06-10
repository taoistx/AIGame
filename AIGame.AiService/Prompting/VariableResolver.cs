using System.Text.Json;

namespace AIGame.AiService.Prompting;

/// <summary>
/// Resolves dot-notation paths within data source objects.
/// Uses System.Text.Json to navigate nested structures.
/// </summary>
public class VariableResolver
{
    /// <summary>
    /// Resolve a dot-notation path (e.g. "personality" or "npc.name")
    /// from the given data source object.
    /// </summary>
    public string Resolve(object? dataSource, string path)
    {
        if (dataSource == null) return string.Empty;

        if (dataSource is JsonElement element)
            return ResolveFromJsonElement(element, path);

        // Fallback: use string representation for simple types
        if (path == string.Empty || path == ".")
            return dataSource.ToString() ?? string.Empty;

        // If it's a dictionary-like object, try reflection
        var dict = GetDictionary(dataSource);
        if (dict != null && dict.TryGetValue(path, out var val))
            return val?.ToString() ?? string.Empty;

        return string.Empty;
    }

    private static string ResolveFromJsonElement(JsonElement element, string path)
    {
        var parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries);
        JsonElement current = element;

        foreach (var part in parts)
        {
            if (current.ValueKind != JsonValueKind.Object)
                return string.Empty;

            if (!current.TryGetProperty(part, out current))
                return string.Empty;
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString() ?? string.Empty,
            JsonValueKind.Number => current.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => string.Empty,
            JsonValueKind.Array => current.GetRawText(),
            JsonValueKind.Object => current.GetRawText(),
            _ => current.GetRawText()
        };
    }

    private static Dictionary<string, object?>? GetDictionary(object obj)
    {
        if (obj is Dictionary<string, object?> dict)
            return dict;

        // Check for Dictionary<string, object> variant
        var type = obj.GetType();
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
        {
            var args = type.GetGenericArguments();
            if (args[0] == typeof(string) && args[1] == typeof(object))
            {
                var result = new Dictionary<string, object?>();
                var enumerable = type.GetMethod("GetEnumerator")?.Invoke(obj, null);
                if (enumerable != null)
                {
                    var enumeratorType = enumerable.GetType();
                    var moveNext = enumeratorType.GetMethod("MoveNext");
                    var currentProp = enumeratorType.GetProperty("Current");
                    while (moveNext != null && (bool)moveNext.Invoke(enumerable, [])!)
                    {
                        var kvp = currentProp?.GetValue(enumerable);
                        var key = kvp?.GetType().GetProperty("Key")?.GetValue(kvp) as string;
                        var value = kvp?.GetType().GetProperty("Value")?.GetValue(kvp);
                        if (key != null)
                            result[key] = value;
                    }
                }
                return result;
            }
        }
        return null;
    }
}
