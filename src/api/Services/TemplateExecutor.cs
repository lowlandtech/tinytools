using System.Text.Json;
using LowlandTech.TinyTools.Core.Abstractions;

namespace LowlandTech.TinyTools.Api.Services;

/// <summary>
/// Renders through this repository's own engine. The engine is stateless, so a
/// singleton keeps one instance for the process instead of one per request.
/// </summary>
public sealed class TemplateExecutor : ITemplateExecutor
{
    private readonly TinyTemplateEngine _engine = new();

    public string Render(string template, string json) => _engine.Render(template, BuildContext(json));

    public TemplateValidation Validate(string template, string json, string expectedText)
    {
        var output = Normalize(Render(template, json));
        var expected = Normalize(expectedText);
        return new TemplateValidation(string.Equals(output, expected, StringComparison.Ordinal), output, expected);
    }

    private static string Normalize(string value) => value.ReplaceLineEndings("\n").Trim();

    private static ExecutionContext BuildContext(string json)
    {
        var context = new ExecutionContext();
        using var document = JsonDocument.Parse(json);
        if (Convert(document.RootElement) is not Dictionary<string, object?> values)
            return context;

        // The model is exposed twice, deliberately.
        //
        // Every documented example, every template in this repository and the editor's own
        // placeholder address data as ${Context.Model.Name}. Setting only the root keys - which is
        // what this used to do - meant that form resolved to nothing while ${Name} worked, so a
        // correct template rendered as if its data were missing. The root keys stay because a
        // template that uses ${Name} is equally valid and already shipped in the test suite.
        context.Set("Model", values);
        foreach (var (key, value) in values)
            context.Set(key, value);

        return context;
    }

    private static object? Convert(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject()
            .ToDictionary(property => property.Name, property => Convert(property.Value), StringComparer.OrdinalIgnoreCase),
        JsonValueKind.Array => element.EnumerateArray().Select(Convert).ToList(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.TryGetInt64(out var integer) ? integer : element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };
}
