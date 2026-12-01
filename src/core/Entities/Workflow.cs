namespace LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// A workflow authored by a user, stored as data.
///
/// It is deliberately a thin container: the definition lives in its versions so that history is preserved, and this
/// row carries only what identifies the workflow and which version is current. Nothing here is executable - the API
/// is a data store, so a stored command is bytes.
/// </summary>
public class Workflow
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<WorkflowVersion> Versions { get; set; } = [];
}
