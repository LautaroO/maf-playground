using MafPlayground.AI.Agents.BasicRagAgent;
using MafPlayground.AI.Agents.HelpAgent;
using MafPlayground.AI.Runtime.Agents;
using MafPlayground.AI.Runtime.Configuration;
using Microsoft.Agents.AI;

namespace MafPlayground.AI.Agents.BasicRagAgent
{
    /// <summary>Native agent for the host's default execution profile of the basic RAG entity.</summary>
    public interface IBasicRagAgentSource : IMafAgentSource;

    internal sealed class BasicRagAgentSource(
        IServiceProvider services,
        IAIEntityRuntimeOptionsResolver runtimeOptions) : IBasicRagAgentSource, IDisposable
    {
        private readonly OwnedAgent agent = new(own =>
            GroundedAgentProfiles.CreateRag(services, runtimeOptions.Resolve("basic-rag-agent"), own));

        public AIAgent Agent => agent.Value;

        public void Dispose() => agent.Dispose();
    }
}

namespace MafPlayground.AI.Agents.HelpAgent
{
    /// <summary>Native agent for the host's default execution profile of the repository help entity.</summary>
    public interface IHelpAgentSource : IMafAgentSource;

    internal sealed class HelpAgentSource(
        IServiceProvider services,
        IAIEntityRuntimeOptionsResolver runtimeOptions) : IHelpAgentSource, IDisposable
    {
        private readonly OwnedAgent agent = new(own =>
            GroundedAgentProfiles.CreateHelp(services, runtimeOptions.Resolve("repository-help-agent"), own));

        public AIAgent Agent => agent.Value;

        public void Dispose() => agent.Dispose();
    }
}

namespace MafPlayground.AI.Agents
{
    /// <summary>Creates an agent once and disposes the resources it registered, in reverse order.</summary>
    internal sealed class OwnedAgent : IDisposable
    {
        private readonly List<IDisposable> resources = [];
        private readonly Lazy<AIAgent> agent;
        private bool disposed;

        public OwnedAgent(Func<Action<IDisposable>, AIAgent> create)
        {
            ArgumentNullException.ThrowIfNull(create);
            agent = new(() => create(resources.Add));
        }

        public AIAgent Value
        {
            get
            {
                ObjectDisposedException.ThrowIf(disposed, this);
                return agent.Value;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            for (int index = resources.Count - 1; index >= 0; index--) resources[index].Dispose();
            resources.Clear();
        }
    }
}
