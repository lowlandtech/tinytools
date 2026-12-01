namespace LowlandTech.TinyTools.Frontend.Features.Workflows;

/// <summary>
/// One editable step in the workflow editor.
///
/// It wraps <see cref="WorkflowStep"/> rather than replacing it: the contract is what gets saved, and a parallel
/// model would be a second definition that could disagree with the first. What this adds is only editing state -
/// which row is open, and whether it is new.
/// </summary>
public sealed class WorkflowStepEditor
{
    // ── the contract's fields, in the order the editor shows them ────────────
    public string? Id { get; set; }

    /// <summary>`template` or `command`. The guard refuses anything else.</summary>
    public string Type { get; set; } = "template";

    public string? Template { get; set; }

    /// <summary>The pinned template version. A workflow must not drift when a template's default changes.</summary>
    public Guid? TemplateVersionId { get; set; }

    public string? Output { get; set; }

    public string? Command { get; set; }

    public List<string> Args { get; set; } = [];

    public string? WorkingDirectory { get; set; }

    public string When { get; set; } = "always";

    public string? ForEach { get; set; }

    public string Item { get; set; } = "item";

    /// <summary>True when this step is a command, so the editor shows the command fields.</summary>
    public bool IsCommand => string.Equals(Type, "command", StringComparison.OrdinalIgnoreCase);

    /// <summary>Args as the single line a user types, space-separated.</summary>
    public string ArgsText
    {
        get => string.Join(' ', Args);
        set => Args = [.. (value ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }

    /// <summary>
    /// The contract step this editor describes.
    ///
    /// The pinned version rides along as an argument the contract does not have a field for, so it is carried in
    /// `Id`'s companion field on the definition rather than invented here - see
    /// <see cref="WorkflowDefinitionDocument"/> for where pins are stored.
    /// </summary>
    public WorkflowStep ToStep() => new()
    {
        Id = Id,
        Type = Type,
        Template = Template,
        Output = Output,
        Command = Command,
        Args = Args,
        WorkingDirectory = WorkingDirectory,
        When = When,
        ForEach = ForEach,
        Item = Item,
    };

    public static WorkflowStepEditor FromStep(WorkflowStep step) => new()
    {
        Id = step.Id,
        Type = step.Type,
        Template = step.Template,
        Output = step.Output,
        Command = step.Command,
        Args = [.. step.Args],
        WorkingDirectory = step.WorkingDirectory,
        When = step.When,
        ForEach = step.ForEach,
        Item = step.Item,
    };
}
