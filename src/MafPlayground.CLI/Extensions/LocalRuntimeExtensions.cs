using MafPlayground.AI;
using MafPlayground.AI.Agents.BasicRagAgent;
using MafPlayground.AI.Agents.HelpAgent;
using MafPlayground.AI.Resilience;
using MafPlayground.AI.Runtime;
using MafPlayground.AI.Runtime.Configuration;
using MafPlayground.AI.Workflows.Translation;
using MafPlayground.CLI.Documentation;
using MafPlayground.CLI.Helpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MafPlayground.CLI.Extensions;

/// <summary>The single composition of the local CLI, DevUI, and TUI hosts: every sample entity through the runtime registry.</summary>
internal static class LocalRuntimeExtensions
{
    public static AIBuilder AddLocalRuntime(
        this IServiceCollection services,
        IConfiguration configuration,
        AIModelSelection? defaultModel = null,
        AIStartupValidationMode validationMode = AIStartupValidationMode.Strict)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalUserContext();
        services.ConfigureLocalEntityOptions(configuration);
        AIBuilder builder = services
            .AddAIRuntime(configuration, validationMode)
            .AddMafPlaygroundSampleEntities();
        if (defaultModel is not null)
        {
            services.PostConfigure<AIRuntimeOptions>(options =>
                options.Defaults.Model = defaultModel.ToString());
        }

        services.AddInMemoryAgentSessions();
        services.AddConfiguredAIProviders(configuration);
        return builder;
    }

    private static void ConfigureLocalEntityOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHelpAgentDefinition(RepositoryHelpAgentConfiguration.Definition);
        services.AddSingleton<IHelpCapabilityCatalog>(
            new SystemCommandLineHelpCapabilityCatalog(Parser.CreateRootCommand()));
        services.Configure<BasicRagAgentOptions>(
            configuration.GetSection(BasicRagAgentOptions.ConfigurationSectionName));
        services.Configure<HelpAgentOptions>(
            configuration.GetSection(
                RepositoryHelpAgentConfiguration.ConfigurationSectionName));
        services.Configure<AIResilienceOptions>(
            configuration.GetSection(AIResilienceOptions.ConfigurationSectionName));
        services.Configure<TranslationWorkflowOptions>(
            configuration.GetSection("AI:Workflows:Translation"));
    }
}
