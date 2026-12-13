using MafPlayground.AI.Observability;

namespace MafPlayground.AI.Guards.Content;

public enum ContentOrigin
{
    UserInput,
    AgentOutput,
    ToolArgument,
    ToolResult,
    RetrievedContent,
}

public sealed record ContentFinding(string Category, int Start, int Length);

public sealed record ContentInspectionResult(IReadOnlyList<ContentFinding> Findings)
{
    public bool ContainsSensitiveData => Findings.Count > 0;
}

public interface IContentInspector
{
    ValueTask<ContentInspectionResult> InspectAsync(
        string content,
        ContentOrigin origin,
        CancellationToken cancellationToken = default);
}

public sealed class ContentGuard(IContentInspector inspector)
{
    public async ValueTask<string> ApplyAsync(
        string content,
        GuardAction action,
        ContentOrigin origin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (action == GuardAction.Allow || content.Length == 0)
        {
            return content;
        }

        ContentInspectionResult inspection = await inspector
            .InspectAsync(content, origin, cancellationToken)
            .ConfigureAwait(false);
        if (!inspection.ContainsSensitiveData)
        {
            return content;
        }

        GuardTelemetry.RecordContentDecision(origin, action, inspection.Findings);
        if (action == GuardAction.Block)
        {
            throw new ContentGuardRejectedException(
                origin,
                inspection.Findings.Select(finding => finding.Category).Distinct().ToArray());
        }

        return Redact(content, inspection.Findings);
    }

    private static string Redact(string content, IReadOnlyList<ContentFinding> findings)
    {
        Dictionary<string, int> categoryCounts = new(StringComparer.Ordinal);
        List<ContentFinding> nonOverlapping = [];
        int nextAvailableIndex = 0;
        foreach (ContentFinding finding in findings
            .OrderBy(finding => finding.Start)
            .ThenByDescending(finding => finding.Length))
        {
            if (finding.Start < nextAvailableIndex)
            {
                continue;
            }

            nonOverlapping.Add(finding);
            nextAvailableIndex = finding.Start + finding.Length;
        }

        System.Text.StringBuilder builder = new(content.Length);
        int position = 0;
        foreach (ContentFinding finding in nonOverlapping)
        {
            builder.Append(content, position, finding.Start - position);
            int ordinal = categoryCounts.TryGetValue(finding.Category, out int count)
                ? count + 1
                : 1;
            categoryCounts[finding.Category] = ordinal;
            builder.Append('<').Append(finding.Category).Append('_').Append(ordinal).Append('>');
            position = finding.Start + finding.Length;
        }

        builder.Append(content, position, content.Length - position);
        return builder.ToString();
    }
}

public sealed class ContentGuardRejectedException(
    ContentOrigin origin,
    IReadOnlyList<string> categories)
    : InvalidOperationException(
        $"Content was rejected by the {origin} policy because it contains protected data categories: " +
        $"{string.Join(", ", categories)}.")
{
    public ContentOrigin Origin { get; } = origin;

    public IReadOnlyList<string> Categories { get; } = categories;
}
