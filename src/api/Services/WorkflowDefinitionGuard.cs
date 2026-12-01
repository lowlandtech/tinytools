namespace LowlandTech.TinyTools.Api.Services;

/// <summary>
/// Refuses a workflow definition the contract cannot describe.
///
/// The checks are deliberately about <b>shape</b>, not about meaning: the API does not know what a command does, so
/// it cannot judge whether one is sensible. It can judge whether a step of type <c>command</c> carries a command,
/// and whether the JSON parses at all - and refusing those is what stops a partial version being persisted and
/// discovered later by the CLI.
/// </summary>
public static class WorkflowDefinitionGuard
{
    /// <summary>The step types the contract defines. Anything else is refused rather than stored and ignored.</summary>
    public static IReadOnlyList<string> KnownStepTypes { get; } = ["template", "command"];

    /// <summary>
    /// Throws <see cref="WorkflowDefinitionException"/> when the payload is not a valid workflow definition.
    /// </summary>
    public static void EnsureValid(string? definition)
    {
        if (string.IsNullOrWhiteSpace(definition))
            throw new WorkflowDefinitionException("A workflow definition is required.");

        WorkflowDefinition parsed;

        try
        {
            parsed = JsonSerializer.Deserialize<WorkflowDefinition>(definition, Options)
                ?? throw new WorkflowDefinitionException("A workflow definition is required.");
        }
        catch (JsonException exception)
        {
            throw new WorkflowDefinitionException($"The workflow definition is not valid JSON: {exception.Message}");
        }

        if (parsed.Steps.Count == 0)
            throw new WorkflowDefinitionException("A workflow must contain at least one step.");

        foreach (var (step, index) in parsed.Steps.Select((value, position) => (value, position)))
        {
            var type = step.Type?.Trim() ?? string.Empty;

            if (!KnownStepTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
                throw new WorkflowDefinitionException(
                    $"Step {index + 1} has unsupported type '{step.Type}'. Known types: {string.Join(", ", KnownStepTypes)}.");

            if (string.Equals(type, "command", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(step.Command))
                throw new WorkflowDefinitionException($"Step {index + 1} is a command step and requires a command.");

            if (string.Equals(type, "template", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(step.Template))
                throw new WorkflowDefinitionException($"Step {index + 1} is a template step and requires a template.");
        }
    }

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}

/// <summary>A refused payload. Carries the reason so the caller is told what to fix.</summary>
public sealed class WorkflowDefinitionException(string message) : Exception(message);
