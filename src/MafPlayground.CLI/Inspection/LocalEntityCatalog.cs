using MafPlayground.AI;
using MafPlayground.AI.Abstractions;
using MafPlayground.AI.Runtime.Registry;
using MafPlayground.AI.Runtime.Workflows;
using MafPlayground.CLI.Extensions;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MafPlayground.CLI.Inspection;

internal enum LocalEntityKind
{
    Agent,
    Workflow,
}

internal sealed record LocalEntityDescriptor(
    string Id,
    LocalEntityKind Kind,
    string Description,
    Type InputType,
    object InputExample,
    bool RequiresRetrieval = false,
    bool IsArchived = false);

/// <summary>Local view of the runtime entity registry; metadata comes from the sample entity registrations.</summary>
internal static class LocalEntityCatalog
{
    /// <summary>Entities whose knowledge search needs the PostgreSQL retrieval infrastructure this host wires.</summary>
    private static readonly HashSet<string> RetrievalEntityIds =
        new(["basic-rag-agent", "repository-help-agent"], StringComparer.OrdinalIgnoreCase);

    public static AIEntityInspectionContext InspectionContext { get; } = new("local");

    public static IReadOnlyList<LocalEntityDescriptor> All { get; } = Create();

    public static LocalEntityDescriptor? Find(
        LocalEntityKind kind,
        string id) =>
        All.FirstOrDefault(entity =>
            entity.Kind == kind &&
            entity.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Resolves the native agent of a registered entity from an execution scope.</summary>
    public static AIAgent GetAgent(IServiceProvider scopedServices, string entityId) =>
        Inspection(scopedServices).GetAgentSource(entityId, InspectionContext)?.Agent
        ?? throw new InvalidOperationException($"Entity '{entityId}' does not provide a native agent.");

    /// <summary>Resolves the native workflow source of a registered entity from an execution scope.</summary>
    public static IMafWorkflowSource GetWorkflowSource(IServiceProvider scopedServices, string entityId) =>
        Inspection(scopedServices).GetWorkflowSource(entityId, InspectionContext)
        ?? throw new InvalidOperationException($"Entity '{entityId}' does not provide a native workflow.");

    /// <summary>Builds the registered workflow graph without a model selection or model calls.</summary>
    public static Workflow CreateWorkflowDiagram(IConfiguration configuration, string entityId)
    {
        ServiceCollection services = new();
        services.AddLocalRuntime(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        return GetWorkflowSource(scope.ServiceProvider, entityId).CreateWorkflow();
    }

    private static IAIEntityInspection Inspection(IServiceProvider scopedServices) =>
        scopedServices.GetRequiredService<IAIEntityInspection>();

    private static LocalEntityDescriptor[] Create() => new ServiceCollection()
        .ConfigureAIEntities()
        .AddMafPlaygroundSampleEntities()
        .Registrations
        .Select(registration => new LocalEntityDescriptor(
            registration.Descriptor.Id,
            registration.Descriptor.Kind == AIEntityKind.Workflow
                ? LocalEntityKind.Workflow
                : LocalEntityKind.Agent,
            registration.Descriptor.Description,
            registration.Descriptor.InputType,
            registration.InputExample ?? throw new InvalidOperationException(
                $"Entity '{registration.Descriptor.Id}' must register an input example."),
            RetrievalEntityIds.Contains(registration.Descriptor.Id)))
        .ToArray();
}
