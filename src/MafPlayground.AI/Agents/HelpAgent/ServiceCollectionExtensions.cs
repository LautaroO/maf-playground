using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MafPlayground.AI.Agents.HelpAgent;

public static class HelpAgentServiceCollectionExtensions
{
    /// <summary>Registers the host-owned identity and instructions used by the repository help agent entity.</summary>
    public static IServiceCollection AddHelpAgentDefinition(
        this IServiceCollection services,
        HelpAgentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(definition);

        services.TryAddSingleton(definition);
        return services;
    }

    internal static IServiceCollection AddHelpAgentOptions(this IServiceCollection services)
    {
        services.AddOptions<HelpAgentOptions>()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.KnowledgeBase),
                "Help agent requires a knowledge base.")
            .Validate(
                options => options.Retrieval.TopK > 0,
                "Help agent retrieval TopK must be greater than zero.")
            .Validate(
                options => options.Retrieval.MinimumSimilarity is >= 0 and <= 1,
                "Help agent retrieval MinimumSimilarity must be between zero and one.")
            .Validate(
                options => options.Retrieval.MaximumAdditionalSearches >= 0,
                "Help agent retrieval MaximumAdditionalSearches cannot be negative.")
            .Validate(
                options => options.Retrieval.MaximumQueryCharacters > 0,
                "Help agent retrieval MaximumQueryCharacters must be greater than zero.")
            .ValidateOnStart();
        return services;
    }
}
