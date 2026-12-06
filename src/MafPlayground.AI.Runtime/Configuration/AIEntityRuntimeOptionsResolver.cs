using Microsoft.Extensions.Options;
using MafPlayground.AI.Runtime.Registry;

namespace MafPlayground.AI.Runtime.Configuration;

internal sealed class AIEntityRuntimeOptionsResolver(
    IOptions<AIRuntimeOptions> options,
    IOptions<MafPlayground.AI.Resilience.AIResilienceOptions> legacyResilience)
    : IAIEntityRuntimeOptionsResolver
{
    public ResolvedAIEntityRuntimeOptions Resolve(string entityId) => Resolve(entityId, new());

    public ResolvedAIEntityRuntimeOptions Resolve(string entityId, AIExecutionProfileOptions profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        AIRuntimeOptions configuration = options.Value;
        _ = configuration.Entities.TryGetValue(entityId, out AIEntityRuntimeOptions? entity);
        string? model = profile.Model?.ToString() ?? entity?.Model ?? configuration.Defaults.Model;
        if (!AIModelSelection.TryParse(model, out AIModelSelection? selection))
        {
            throw new InvalidOperationException(
                $"AI entity '{entityId}' requires a model in provider:model format.");
        }

        string guardProfile = profile.GuardProfile ?? ResolveConfiguredGuardProfile(configuration, entity);
        TimeSpan timeout = profile.ModelCallTimeout ?? entity?.ModelCallTimeout ?? configuration.Defaults.ModelCallTimeout ??
            legacyResilience.Value.ModelCallTimeout;
        if (string.IsNullOrWhiteSpace(guardProfile) || timeout <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"AI entity '{entityId}' has invalid guard or timeout configuration.");
        }

        return new ResolvedAIEntityRuntimeOptions(selection, guardProfile, timeout);
    }

    public string ResolveGuardProfile(string entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        AIRuntimeOptions configuration = options.Value;
        _ = configuration.Entities.TryGetValue(entityId, out AIEntityRuntimeOptions? entity);
        string guardProfile = ResolveConfiguredGuardProfile(configuration, entity);
        return string.IsNullOrWhiteSpace(guardProfile)
            ? throw new InvalidOperationException($"AI entity '{entityId}' has an invalid guard profile.")
            : guardProfile;
    }

    private static string ResolveConfiguredGuardProfile(AIRuntimeOptions configuration, AIEntityRuntimeOptions? entity) =>
        entity?.GuardProfile ?? configuration.Defaults.GuardProfile ?? MafPlayground.AI.Guards.GuardProfileNames.Default;
}
