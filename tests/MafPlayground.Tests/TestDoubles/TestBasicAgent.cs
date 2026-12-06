using MafPlayground.AI;
using MafPlayground.AI.Agents.BasicAgent;
using MafPlayground.AI.Guards;
using MafPlayground.AI.Runtime.Configuration;
using MafPlayground.AI.Runtime.Providers;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace MafPlayground.Tests;

/// <summary>
/// The registered basic-agent entity over an undecorated test chat client with guards disabled,
/// so tests observe the agent definition, tools, context, and telemetry directly.
/// </summary>
internal sealed class TestBasicAgent : IDisposable
{
    private const string DisabledGuardProfile = "test-disabled";
    private readonly ServiceProvider _provider;

    private TestBasicAgent(IChatClient chatClient, string timeZoneId)
    {
        ServiceCollection services = new();
        services.AddSingleton<IAIChatClientFactory>(new UndecoratedChatClientFactory(chatClient));
        services.AddSingleton<IUserContextAccessor>(new FakeUserContextAccessor(new UserContext(
        [
            new KeyValuePair<string, string>(UserContextKeys.TimeZone, timeZoneId),
        ])));
        services.AddTestAIRuntime("test:basic").AddBasicAgentEntity();
        services.Configure<AIGuardOptions>(options => options.Profiles[DisabledGuardProfile] = new());
        services.Configure<AIRuntimeOptions>(options => options.Defaults.GuardProfile = DisabledGuardProfile);
        _provider = services.BuildServiceProvider();
        Agent = _provider.GetRequiredService<IBasicAgentSource>().Agent;
    }

    public AIAgent Agent { get; }

    public static TestBasicAgent Create(IChatClient chatClient, string timeZoneId = "UTC") =>
        new(chatClient, timeZoneId);

    public void Dispose() => _provider.Dispose();

    private sealed class UndecoratedChatClientFactory(IChatClient chatClient) : IAIChatClientFactory
    {
        public IChatClient Create(string entityId) => chatClient;

        public IChatClient Create(ResolvedAIEntityRuntimeOptions options) => chatClient;
    }
}
