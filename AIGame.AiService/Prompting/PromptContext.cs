namespace AIGame.AiService.Prompting;

/// <summary>
/// Runtime data bag for prompt assembly.
/// Each DataSource key corresponds to a TemplateVariable.Source value.
/// </summary>
public class PromptContext
{
    public Dictionary<string, object?> DataSources { get; init; } = new();

    /// <summary>Set a strongly-typed data source.</summary>
    public void SetSource<T>(string name, T data) where T : class
        => DataSources[name] = data;

    /// <summary>Get a strongly-typed data source.</summary>
    public T? GetSource<T>(string name) where T : class
        => DataSources.GetValueOrDefault(name) as T;
}
