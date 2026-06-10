using AIGame.AiService.Configuration;

namespace AIGame.AiService.Abstractions;

public interface IConfigLoader
{
    AiConfig LoadConfig(string filePath);
    AiConfig LoadConfig(Stream stream);
}
