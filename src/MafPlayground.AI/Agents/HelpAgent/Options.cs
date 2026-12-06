using MafPlayground.AI.Agents.BasicRagAgent;

namespace MafPlayground.AI.Agents.HelpAgent;

public sealed class HelpAgentOptions
{
    public string KnowledgeBase { get; set; } = "Help";

    public RagRetrievalOptions Retrieval { get; set; } = new();
}
