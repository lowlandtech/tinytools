namespace LowlandTech.TinyTools.Frontend.Features.Workflows;

/// <summary>
/// The document a workflow version stores.
///
/// It is the existing <see cref="WorkflowDefinition"/> plus the template-version pins, because the contract has no
/// field for a pin: `Template` names a template, and a workflow must also say *which version* of it. Adding the pin
/// here rather than editing the shared contract keeps the generic runner contract unchanged while letting a
/// published workflow stay reproducible - a changed template default must not silently change it.
/// </summary>
public sealed class WorkflowDefinitionDocument
{
    /// <summary>The contract's own name field.</summary>
    public string? Name { get; set; }

    public Dictionary<string, object?> Variables { get; set; } = new(StringComparer.Ordinal);

    public List<WorkflowStep> Steps { get; set; } = [];

    /// <summary>
    /// Pinned template versions, keyed by step id.
    ///
    /// A step id is the natural key: it is already the way a step is referred to in output and results, and it
    /// survives reordering in a way a positional index would not.
    /// </summary>
    public Dictionary<string, Guid> TemplateVersionPins { get; set; } = new(StringComparer.Ordinal);

    /// <summary>The contract view, for a runner that does not care about pins.</summary>
    public WorkflowDefinition ToDefinition() => new()
    {
        Name = Name,
        Variables = Variables,
        Steps = Steps,
    };

    public static WorkflowDefinitionDocument FromDefinition(WorkflowDefinition definition) => new()
    {
        Name = definition.Name,
        Variables = definition.Variables,
        Steps = definition.Steps,
    };

    /// <summary>
    /// The options used to read and write a document.
    ///
    /// Case-insensitive because the wire format is camelCase while these properties are PascalCase, and symmetric
    /// because a document written with these options must always be readable by them.
    /// </summary>
    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web);
}
