using Microsoft.Extensions.DependencyInjection;

namespace MafPlayground.AI.Agents.BasicRagAgent;

internal static class BasicRagAgentServiceCollectionExtensions
{
    internal static IServiceCollection AddBasicRagAgentOptions(this IServiceCollection services)
    {
        services.AddOptions<BasicRagAgentOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.KnowledgeBase),
                "Basic RAG agent requires a knowledge base.")
            .Validate(
                options => options.Retrieval.TopK > 0,
                "Basic RAG agent retrieval TopK must be greater than zero.")
            .Validate(
                options => options.Retrieval.MinimumSimilarity is >= 0 and <= 1,
                "Basic RAG agent retrieval MinimumSimilarity must be between zero and one.")
            .Validate(
                options => options.Retrieval.MaximumAdditionalSearches >= 0,
                "Basic RAG agent retrieval MaximumAdditionalSearches cannot be negative.")
            .Validate(
                options => options.Retrieval.MaximumQueryCharacters > 0,
                "Basic RAG agent retrieval MaximumQueryCharacters must be greater than zero.")
            .ValidateOnStart();
        return services;
    }
}
