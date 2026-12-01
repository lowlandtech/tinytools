namespace LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// One immutable version of a workflow definition.
///
/// The payload is stored as JSON rather than as normalized step rows. A workflow's steps are an ordered list whose
/// shape is the contract's; storing them as columns would mean a schema change every time a step field is added,
/// and an order column that could disagree with the list. The JSON is the definition, exactly as authored.
///
/// There is no update route for a version: immutability is enforced by the absence of a writer, not by a flag.
/// </summary>
public class WorkflowVersion
{
    public Guid Id { get; set; }

    public Guid WorkflowId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The serialized <c>WorkflowDefinition</c>: name, variables and the ordered steps.
    ///
    /// Kept as text so the API never has to interpret it. Validation reads it; execution happens on the caller's
    /// machine.
    /// </summary>
    public string Definition { get; set; } = "{}";

    /// <summary>The active version is the default one. At most one per workflow.</summary>
    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Workflow Workflow { get; set; } = null!;
}
