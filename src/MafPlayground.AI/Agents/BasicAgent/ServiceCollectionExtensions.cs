using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MafPlayground.AI.Agents.BasicAgent;

internal static class BasicAgentServiceCollectionExtensions
{
    internal static IServiceCollection AddBasicAgentEntityServices(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<Tools.CurrentDateTimeTool>();
        services.TryAddSingleton<UserContextProvider>();
        services.TryAddSingleton<IBasicAgentSource, BasicAgentSource>();
        services.TryAddScoped<BasicAgentEntity>();
        return services;
    }
}
