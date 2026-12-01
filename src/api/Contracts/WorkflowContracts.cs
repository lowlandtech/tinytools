namespace LowlandTech.TinyTools.Api.Contracts;

/// <summary>
/// The wire shape of a workflow: identity and which version is current.
/// </summary>
public sealed record WorkflowResponse(
    Guid Id,
    string Name,
    bool IsActive,
    IReadOnlyList<WorkflowVersionSummaryResponse> Versions,
    Guid? DefaultVersionId);

/// <summary>What a version is, without its payload. Used where the definition would be noise.</summary>
public sealed record WorkflowVersionSummaryResponse(
    Guid Id,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>
/// One workflow version, payload included.
///
/// <paramref name="Definition"/> is the serialized <c>WorkflowDefinition</c> exactly as authored. It is returned as
/// a string rather than as a typed object because the API does not interpret it - it stores it, and the caller's
/// machine is what reads it.
/// </summary>
public sealed record WorkflowVersionResponse(
    Guid Id,
    Guid WorkflowId,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    string Definition);

/// <summary>What a caller sends to create a workflow and its first version.</summary>
public sealed record CreateWorkflowRequest(string Name, string Definition);

/// <summary>What a caller sends to append a version.</summary>
public sealed record CreateWorkflowVersionRequest(string Name, string Definition);
