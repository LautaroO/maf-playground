using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MafPlayground.AI.Runtime.Configuration;
using MafPlayground.AI.Runtime.Providers;

namespace MafPlayground.AI.Workflows.Translation;

internal static class TranslationWorkflowServiceCollectionExtensions
{
    internal static IServiceCollection AddTranslationWorkflowServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<TranslationWorkflowOptions>()
            .Validate(
                options => options.MaxTargetLanguages > 0,
                "TranslationWorkflow:MaxTargetLanguages must be greater than zero.")
            .Validate(
                options => options.MaxInputCharacters > 0,
                "TranslationWorkflow:MaxInputCharacters must be greater than zero.")
            .Validate(
                options => options.MaxTranslationRetries >= 0,
                "TranslationWorkflow:MaxTranslationRetries cannot be negative.")
            .Validate(
                options => options.MinimumValidationConfidence is >= 0 and <= 1,
                "TranslationWorkflow:MinimumValidationConfidence must be between zero and one.")
            .Validate(
                options => options.SupportedTargetLanguages is { Length: > 0 },
                "TranslationWorkflow:SupportedTargetLanguages must contain at least one language.")
            .ValidateOnStart();
        services.TryAddSingleton<ITranslationModel>(provider =>
            new DeferredTranslationModel(() => new ChatClientTranslationModel(
                provider.GetRequiredService<IAIChatClientFactory>()
                    .Create("translation-workflow"))));
        services.TryAddSingleton<TranslationService>();
        services.TryAddSingleton<TranslationWorkflowFactory>();
        services.TryAddSingleton<ITranslationWorkflowSource>(provider => new TranslationWorkflowSource(
            provider.GetRequiredService<TranslationWorkflowFactory>(),
            provider.GetRequiredService<IAIEntityRuntimeOptionsResolver>().ResolveGuardProfile("translation-workflow")));
        services.TryAddScoped<TranslationWorkflowEntity>();
        return services;
    }
}
