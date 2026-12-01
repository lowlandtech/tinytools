namespace LowlandTech.TinyTools.Core.Abstractions;

/// <summary>
/// What the workspace needs from a workflow store.
///
/// Deliberately narrow: append a version, never update one. Immutability is expressed by this interface having no
/// method that could change history, so a caller cannot accidentally ask for it.
/// </summary>
public interface IWorkflowLibrary
{
    Task<List<Workflow>> ListAsync(CancellationToken ct = default);

    Task<Workflow?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>One exact version's serialized definition, or null when it does not exist.</summary>
    Task<string?> GetVersionDefinitionAsync(Guid workflowId, Guid versionId, CancellationToken ct = default);

    Task<Workflow> CreateAsync(string name, string definition, CancellationToken ct = default);

    Task AppendVersionAsync(Guid workflowId, string name, string definition, CancellationToken ct = default);

    Task SetDefaultVersionAsync(Guid workflowId, Guid versionId, CancellationToken ct = default);

    Task ClearDefaultVersionAsync(Guid workflowId, CancellationToken ct = default);
}
