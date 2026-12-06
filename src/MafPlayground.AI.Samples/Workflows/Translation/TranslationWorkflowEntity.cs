using MafPlayground.AI.Abstractions;
using MafPlayground.AI.Runtime.Workflows;
using Microsoft.Agents.AI.Workflows;

namespace MafPlayground.AI.Workflows.Translation;

public sealed class TranslationWorkflowEntity(
    ITranslationWorkflowSource source,
    IMafWorkflowRunner runner) :
    IAIEntity<TranslationWorkflowRequest, TranslationWorkflowResult>, IMafWorkflowSource, IMafWorkflowStreamSource
{
    public Workflow CreateWorkflow() => source.CreateWorkflow();
    public Workflow CreateWorkflowForDevUI(string workflowName) => source.CreateWorkflowForDevUI(workflowName);
    public IAsyncEnumerable<WorkflowEvent> RunStreamingAsync(object input, CancellationToken cancellationToken) =>
        source.RunStreamingAsync(input, cancellationToken);

    public async ValueTask<TranslationWorkflowResult> ExecuteAsync(
        TranslationWorkflowRequest input,
        AIExecutionContext context,
        CancellationToken cancellationToken)
    {
        TranslationWorkflowRequest validated = source.Validate(input);
        return await runner.RunAsync<TranslationWorkflowInput, TranslationWorkflowResult>(
            source.CreateWorkflow(),
            new TranslationWorkflowInput(validated.Text, validated.TargetLanguages),
            cancellationToken, context.Observer).ConfigureAwait(false);
    }
}

/// <summary>Translation workflow source bound to one guard profile: the entity's resolved runtime guard.</summary>
public interface ITranslationWorkflowSource : IMafWorkflowSource, IMafWorkflowStreamSource
{
    TranslationWorkflowRequest Validate(TranslationWorkflowRequest request);
}

internal sealed class TranslationWorkflowSource(TranslationWorkflowFactory factory, string guardProfile)
    : ITranslationWorkflowSource
{
    public Workflow CreateWorkflow() => factory.Create(guardProfile);

    public Workflow CreateWorkflowForDevUI(string workflowName) =>
        factory.CreateForDevUI(guardProfile, workflowName);

    public TranslationWorkflowRequest Validate(TranslationWorkflowRequest request) =>
        factory.Validate(request);

    /// <summary>Streams one run with per-attempt inspection events for local inspection hosts.</summary>
    public IAsyncEnumerable<WorkflowEvent> RunStreamingAsync(object input, CancellationToken cancellationToken) =>
        new TranslationWorkflowRunner(factory, guardProfile).RunStreamingAsync(
            input as TranslationWorkflowRequest ?? throw new ArgumentException(
                $"The translation workflow requires a {nameof(TranslationWorkflowRequest)}.", nameof(input)),
            includeInspectionEvents: true,
            cancellationToken);
}
