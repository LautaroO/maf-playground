using MafPlayground.AI;
using MafPlayground.AI.Agents.BasicAgent;
using MafPlayground.AI.Agents.BasicRagAgent;
using MafPlayground.AI.Agents.HelpAgent;
using MafPlayground.AI.Runtime.Providers;
using MafPlayground.AI.Workflows.Translation;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MafPlayground.Tests.AI;

public sealed class AIServiceRegistrationTests
{
    [Fact]
    public void EntityRegistration_AddsOnlySelectedEntity()
    {
        ServiceCollection services = new();

        var registrations = services
            .AddTestAIRuntime("fake:model")
            .AddBasicAgentEntity()
            .Registrations;

        Assert.Equal("basic-agent", Assert.Single(registrations).Descriptor.Id);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBasicAgentSource));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(IBasicRagAgentSource));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(IHelpAgentSource));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ITranslationWorkflowSource));
    }

    [Fact]
    public void Runtime_DoesNotRegisterAGlobalChatClient()
    {
        ServiceCollection services = new();
        services.AddSingleton<IChatClientProvider>(new FakeProvider(new FakeChatClient("ok")));
        services.AddTestAIRuntime("fake:model");

        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(IChatClient));
    }

    [Fact]
    public void ChatClientDecorators_AreAppliedByExplicitOrder()
    {
        List<int> applied = [];
        ServiceCollection services = new();
        services.AddSingleton<IChatClientProvider>(new FakeProvider(new FakeChatClient("ok")));
        services.AddTestAIRuntime("fake:model");
        services.AddSingleton<IChatClientDecorator>(new RecordingDecorator(350, applied));
        services.AddSingleton<IChatClientDecorator>(new RecordingDecorator(50, applied));
        using ServiceProvider provider = services.BuildServiceProvider();

        _ = provider.GetRequiredService<IAIChatClientFactory>().Create("any-entity");

        Assert.Equal([50, 350], applied);
    }

    [Fact]
    public void HelpAgentDefinition_PreservesTheFirstHostDefinition()
    {
        HelpAgentDefinition hostDefinition = new(
            "host-help-agent",
            "Host help agent.",
            "Answer host help questions.");
        ServiceCollection services = new();

        services
            .AddHelpAgentDefinition(hostDefinition)
            .AddHelpAgentDefinition(new HelpAgentDefinition(
                "other-help-agent",
                "Other help agent.",
                "Answer other questions."));
        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Same(hostDefinition, provider.GetRequiredService<HelpAgentDefinition>());
    }

    [Fact]
    public void GroundedEntities_RegisterSingletonDefaultSources()
    {
        ServiceCollection services = new();

        services.AddTestAIRuntime("fake:model").AddBasicRagAgentEntity().AddHelpAgentEntity();

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBasicRagAgentSource) &&
            descriptor.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IHelpAgentSource) &&
            descriptor.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public async Task InvalidEntityOptions_FailWhenHostStarts()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IChatClientProvider>(
            new FakeProvider(new FakeChatClient("ok")));
        builder.Services.AddTestAIRuntime("fake:model").AddTranslationWorkflowEntity();
        builder.Services.Configure<TranslationWorkflowOptions>(options =>
            options.MaxTargetLanguages = 0);
        using IHost host = builder.Build();

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    private sealed class RecordingDecorator(int order, ICollection<int> applied)
        : IChatClientDecorator
    {
        public int Order => order;

        public IChatClient Decorate(
            IChatClient chatClient,
            AIModelSelection modelSelection,
            TimeSpan modelCallTimeout)
        {
            applied.Add(order);
            return chatClient;
        }
    }

    private sealed class FakeProvider(IChatClient chatClient) : IChatClientProvider
    {
        public string Name => "fake";

        public IChatClient CreateChatClient(string model) => chatClient;
    }
}
