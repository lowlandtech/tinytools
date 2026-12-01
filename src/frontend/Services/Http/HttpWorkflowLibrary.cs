namespace LowlandTech.TinyTools.Frontend.Services.Http;

/// <summary>
/// The workspace's data path for workflows, over the same HTTP convention as
/// <see cref="HttpTemplateLibrary"/>.
///
/// The page never talks to an <see cref="HttpClient"/> itself, so a stubbed transport is enough to prove the
/// store - which is what keeps the workflow journeys deterministic.
/// </summary>
public sealed class HttpWorkflowLibrary(HttpClient client) : IWorkflowLibrary
{
    /// <summary>The route prefix the server serves workflows under.</summary>
    public const string RoutePrefix = "/api/workflows";

    public async Task<List<Workflow>> ListAsync(CancellationToken ct = default) =>
        await client.GetFromJsonAsync<List<Workflow>>(RoutePrefix, ct) ?? [];

    public async Task<Workflow?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var response = await client.GetAsync($"{RoutePrefix}/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Workflow>(ct);
    }

    /// <summary>One exact version's payload. This is what a step editor opens.</summary>
    public async Task<string?> GetVersionDefinitionAsync(
        Guid workflowId, Guid versionId, CancellationToken ct = default)
    {
        var response = await client.GetAsync($"{RoutePrefix}/{workflowId}/versions/{versionId}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound) return null;

        response.EnsureSuccessStatusCode();

        var version = await response.Content.ReadFromJsonAsync<WorkflowVersionPayload>(ct);

        return version?.Definition;
    }

    public async Task<Workflow> CreateAsync(
        string name, string definition, CancellationToken ct = default)
    {
        var response = await client.PostAsJsonAsync(
            RoutePrefix, new { name, definition }, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<Workflow>(ct)
               ?? throw new InvalidOperationException("The server accepted the workflow but returned no body.");
    }

    /// <summary>
    /// Appends a version. The server is the authority on immutability: it appends, so an earlier version cannot be
    /// changed even if this client asked it to.
    /// </summary>
    public async Task AppendVersionAsync(
        Guid workflowId, string name, string definition, CancellationToken ct = default)
    {
        var response = await client.PostAsJsonAsync(
            $"{RoutePrefix}/{workflowId}/versions", new { name, definition }, ct);

        response.EnsureSuccessStatusCode();
    }

    public async Task SetDefaultVersionAsync(
        Guid workflowId, Guid versionId, CancellationToken ct = default)
    {
        var response = await client.PutAsync(
            $"{RoutePrefix}/{workflowId}/versions/{versionId}/default", null, ct);

        response.EnsureSuccessStatusCode();
    }

    public async Task ClearDefaultVersionAsync(Guid workflowId, CancellationToken ct = default)
    {
        var response = await client.DeleteAsync($"{RoutePrefix}/{workflowId}/default", ct);

        response.EnsureSuccessStatusCode();
    }
}

/// <summary>The version response as the client reads it. Only the payload is needed here.</summary>
public sealed record WorkflowVersionPayload(
    Guid Id,
    Guid WorkflowId,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    string Definition);
