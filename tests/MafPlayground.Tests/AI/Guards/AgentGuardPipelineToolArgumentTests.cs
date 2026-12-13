using System.Runtime.CompilerServices;
using System.Text.Json;
using MafPlayground.AI.Guards;
using MafPlayground.AI.Guards.Content;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace MafPlayground.Tests.AI.Guards;

public sealed class AgentGuardPipelineToolArgumentTests
{
    private const string ToolName = "lookup";

    [Fact]
    public void ToolArgumentsAction_DefaultsToRedact()
    {
        Assert.Equal(GuardAction.Redact, new ContentGuardOptions().ToolArgumentsAction);
    }

    [Fact]
    public async Task RedactPolicy_RedactsStringArgumentsAndStillRunsTheTool()
    {
        List<string> received = [];
        AIFunction tool = AIFunctionFactory.Create(
            (string query) =>
            {
                received.Add(query);
                return "done";
            },
            ToolName);

        await RunAsync(tool, "query", "Buscar pedidos de jane@example.com entre 2020-2026");

        string query = Assert.Single(received);
        Assert.Equal("Buscar pedidos de <EMAIL_1> entre 2020-2026", query);
    }

    [Fact]
    public async Task RedactPolicy_RejectsTypedArgumentsThatContainPersonalData()
    {
        int invocations = 0;
        AIFunction tool = AIFunctionFactory.Create(
            (ContactRequest request) =>
            {
                invocations++;
                return request.Email;
            },
            ToolName);

        await RunAsync(
            tool,
            "request",
            JsonSerializer.SerializeToElement(new { email = "jane@example.com" }));

        Assert.Equal(0, invocations);
    }

    [Fact]
    public async Task RedactPolicy_RunsTypedArgumentsWithoutPersonalData()
    {
        List<string> received = [];
        AIFunction tool = AIFunctionFactory.Create(
            (ContactRequest request) =>
            {
                received.Add(request.Email);
                return "done";
            },
            ToolName);

        await RunAsync(
            tool,
            "request",
            JsonSerializer.SerializeToElement(new { email = "pedido 2024 0001" }));

        Assert.Equal("pedido 2024 0001", Assert.Single(received));
    }

    private static async Task RunAsync(AIFunction tool, string argumentName, object argument)
    {
        AIGuardOptions options = new()
        {
            Profiles = new Dictionary<string, GuardProfileOptions>
            {
                ["pii"] = new()
                {
                    Content = new ContentGuardOptions { Enabled = true },
                },
            },
        };
        AgentGuardPipeline pipeline = new(
            new GuardProfileResolver(Options.Create(options)),
            new GuardExecutionContextAccessor(),
            new ContentGuard(new RegexPiiContentInspector()));
        using ToolCallingChatClient chatClient = new(argumentName, argument);
        AIAgent agent = pipeline.Apply(
            chatClient.AsAIAgent(new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions { Tools = [tool] },
            }),
            "pii");

        await agent.RunAsync("Run the lookup.");

        Assert.Equal(2, chatClient.ModelCalls);
    }

    public sealed record ContactRequest(string Email);

    private sealed class ToolCallingChatClient(string argumentName, object argument) : IChatClient
    {
        private int _modelCalls;

        public int ModelCalls => _modelCalls;

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ChatMessage message = Interlocked.Increment(ref _modelCalls) == 1
                ? new ChatMessage(
                    ChatRole.Assistant,
                    [
                        new FunctionCallContent(
                            "lookup-call",
                            ToolName,
                            new Dictionary<string, object?> { [argumentName] = argument }),
                    ])
                : new ChatMessage(ChatRole.Assistant, "Finished.");
            return Task.FromResult(new ChatResponse(message));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            ChatResponse response = await GetResponseAsync(messages, options, cancellationToken);
            foreach (ChatResponseUpdate update in response.ToChatResponseUpdates())
            {
                yield return update;
            }
        }

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose()
        {
        }
    }
}
