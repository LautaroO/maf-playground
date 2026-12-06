using MafPlayground.AI;
using MafPlayground.AI.Abstractions;
using MafPlayground.CLI.Inspection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MafPlayground.Tests;

public sealed class LocalEntityCatalogTests
{
    [Fact]
    public void All_MirrorsTheRuntimeSampleRegistrations()
    {
        var registrations = new ServiceCollection()
            .ConfigureAIEntities()
            .AddMafPlaygroundSampleEntities()
            .Registrations;

        Assert.Equal(
            registrations.Select(registration => (
                registration.Descriptor.Id,
                registration.Descriptor.Description,
                registration.Descriptor.InputType,
                registration.Descriptor.Kind == AIEntityKind.Workflow)),
            LocalEntityCatalog.All.Select(entity => (
                entity.Id,
                entity.Description,
                entity.InputType,
                entity.Kind == LocalEntityKind.Workflow)));
        Assert.All(LocalEntityCatalog.All, entity => Assert.False(entity.IsArchived));
    }

    [Theory]
    [InlineData("basic-agent", false)]
    [InlineData("basic-rag-agent", true)]
    [InlineData("repository-help-agent", true)]
    [InlineData("translation-workflow", false)]
    public void RequiresRetrieval_OnlyForGroundedEntities(string entityId, bool expected)
    {
        Assert.Equal(expected, Assert.Single(LocalEntityCatalog.All, entity => entity.Id == entityId).RequiresRetrieval);
    }

    [Fact]
    public void CreateWorkflowDiagram_BuildsTheRegisteredGraphWithoutAModel()
    {
        IConfiguration configuration = new ConfigurationBuilder().Build();

        var workflow = LocalEntityCatalog.CreateWorkflowDiagram(configuration, "translation-workflow");

        Assert.Contains("translate-es", workflow.ReflectExecutors().Keys);
        Assert.Contains("validate-fr", workflow.ReflectExecutors().Keys);
    }

    [Fact]
    public void CreateWorkflowDiagram_RejectsAgents()
    {
        Assert.Throws<InvalidOperationException>(() =>
            LocalEntityCatalog.CreateWorkflowDiagram(new ConfigurationBuilder().Build(), "basic-agent"));
    }
}
