using LowlandTech.TinyTools.Workflows;

namespace LowlandTech.TinyTools.Frontend.Features.Workflows;

/// <summary>
/// The workflow authoring state.
///
/// The ordered step list is the document: index 0 is the first step. There is no separate order field, because a
/// second ordering is a way for two things to disagree about which step runs first.
/// </summary>
public record WorkflowState
{
    // ── data ────────────────────────────────────────────────────────────────
    public IReadOnlyList<Workflow> Workflows { get; init; } = [];

    public Workflow? Selected => SelectedId is { } id ? Workflows.FirstOrDefault(w => w.Id == id) : null;

    public Guid? SelectedId { get; init; }

    /// <summary>The definition being edited, or null when none is open.</summary>
    public WorkflowDefinitionDocument? Document { get; init; }

    /// <summary>The ordered steps, which is the document's `Steps` as the editor holds them.</summary>
    public IReadOnlyList<WorkflowStep> Steps { get; init; } = [];

    public string Name { get; init; } = string.Empty;

    // ── editing ─────────────────────────────────────────────────────────────
    public int? OpenStepIndex { get; init; }

    public bool IsDirty { get; init; }

    public bool IsSaving { get; init; }

    public string? Error { get; init; }

    public bool IsLoading { get; init; }

    /// <summary>The workflow version currently being edited, if any.</summary>
    public Guid? CurrentVersionId { get; init; }

    /// <summary>
    /// Why saving is refused, or null when it is allowed.
    ///
    /// Computed from the steps rather than stored, so the button and the refusal can never disagree: a step that is
    /// invalid disables Save and explains itself in the same breath.
    /// </summary>
    public string? SaveRefusal =>
        Steps.Count == 0
            ? "A workflow must contain at least one step."
            : Steps.Select(StepRefusal).FirstOrDefault(reason => reason is not null);

    public bool CanSave => !IsSaving && SaveRefusal is null && (IsDirty || IsSaving);

    // ── single-value views, so a fact can assert one thing ──────────────────

    /// <summary>How many steps the document holds.</summary>
    public int StepCount => Steps.Count;

    /// <summary>The first step type, or empty when there is none.</summary>
    public string FirstType => Steps.Count > 0 ? Steps[0].Type : string.Empty;

    /// <summary>The second step type, or empty when there is none.</summary>
    public string SecondType => Steps.Count > 1 ? Steps[1].Type : string.Empty;

    /// <summary>The second step command, or empty when there is none.</summary>
    public string SecondCommand => Steps.Count > 1 ? Steps[1].Command ?? string.Empty : string.Empty;

    /// <summary>
    /// The first thing wrong with a step, or null.
    ///
    /// These are the same shape rules the API enforces, surfaced before the round trip so a user is told locally
    /// rather than by a server error.
    /// </summary>
    public static string? StepRefusal(WorkflowStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        // The type must be one the contract defines, or the API would refuse the save after a round trip. Being
        // told while typing is better than being told by a server error.
        if (!string.Equals(step.Type, "template", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(step.Type, "command", StringComparison.OrdinalIgnoreCase))
            return "Unsupported step type. Known types: template, command.";

        if (string.Equals(step.Type, "command", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(step.Command))
            return "A command step needs a command.";

        if (string.Equals(step.Type, "template", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(step.Template))
            return "A template step needs a template.";

        return null;
    }
}
