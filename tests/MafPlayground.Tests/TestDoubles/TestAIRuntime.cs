using MafPlayground.AI;
using MafPlayground.AI.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MafPlayground.Tests;

/// <summary>Registers the production AI runtime with an in-memory default model, as a host would from configuration.</summary>
internal static class TestAIRuntime
{
    public static AIBuilder AddTestAIRuntime(this IServiceCollection services, string defaultModel) =>
        services.AddAIRuntime(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AI:Defaults:Model"] = defaultModel,
            })
            .Build());
}
