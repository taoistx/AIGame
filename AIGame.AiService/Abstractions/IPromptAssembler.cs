using AIGame.AiService.Models;
using AIGame.AiService.Prompting;

namespace AIGame.AiService.Abstractions;

public interface IPromptAssembler
{
    AiRequest Assemble(PromptTemplate template, PromptContext context);
}
