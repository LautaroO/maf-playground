using System.Text.Json;

namespace MafPlayground.CLI.Inspection;

/// <summary>Reads the user message from a local agent entity input such as <c>{"message":"..."}</c>.</summary>
internal static class AgentPrompt
{
    public static string Read(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        string? prompt = root.ValueKind switch
        {
            JsonValueKind.String => root.GetString(),
            JsonValueKind.Object => root.EnumerateObject()
                .Where(property => property.NameEquals("message") || property.Name.Equals("message", StringComparison.OrdinalIgnoreCase))
                .Select(property => property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null)
                .FirstOrDefault(),
            _ => null,
        };
        return string.IsNullOrWhiteSpace(prompt)
            ? throw new ArgumentException("Agent input requires a non-empty message.")
            : prompt;
    }
}
