namespace LowlandTech.TinyTools.Api.Services;

/// <summary>
/// Reads and writes workflow definitions as data.
///
/// Three rules shape this service, and each exists because its opposite would lose information or trust:
///
/// - <b>Append only.</b> There is no update method. Immutability is the absence of a writer, not a flag someone
///   could clear.
/// - <b>The definition is opaque.</b> It is validated on the way in and returned verbatim on the way out. The
///   service never rewrites a step, because a rewrite is a silent edit to what the user authored.
/// - <b>Nothing is executed.</b> A command step is text in a JSON payload. The host that stores it cannot run it.
/// </summary>
public sealed class WorkflowService(TinyToolsDbContext database)
{
    /// <summary>The listed workflows, newest name first, with their version summaries.</summary>
    public Task<List<Workflow>> ListAsync(CancellationToken ct = default) =>
        database.Workflows
            .AsNoTracking()
            .Include(workflow => workflow.Versions)
            .OrderBy(workflow => workflow.Name)
            .ToListAsync(ct);

    /// <summary>One workflow with its versions, or null when it does not exist.</summary>
    public Task<Workflow?> GetAsync(Guid id, CancellationToken ct = default) =>
        database.Workflows
            .AsNoTracking()
            .Include(workflow => workflow.Versions)
            .FirstOrDefaultAsync(workflow => workflow.Id == id, ct);

    /// <summary>One exact version, or null. This is the read the CLI performs before running.</summary>
    public Task<WorkflowVersion?> GetVersionAsync(Guid workflowId, Guid versionId, CancellationToken ct = default) =>
        database.WorkflowVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                version => version.Id == versionId && version.WorkflowId == workflowId, ct);

    /// <summary>Creates a workflow with its first version, which becomes the default.</summary>
    public async Task<Workflow> CreateAsync(
        string name, string definition, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        WorkflowDefinitionGuard.EnsureValid(definition);

        var workflow = new Workflow
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            IsActive = true,
        };

        workflow.Versions.Add(new WorkflowVersion
        {
            Id = Guid.NewGuid(),
            WorkflowId = workflow.Id,
            Name = "v1",
            Definition = definition,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
        });

        database.Workflows.Add(workflow);
        await database.SaveChangesAsync(ct);
        return workflow;
    }

    /// <summary>
    /// Appends a version. Earlier versions are untouched, which is what makes history meaningful.
    /// </summary>
    public async Task<WorkflowVersion?> AppendVersionAsync(
        Guid workflowId, string name, string definition, CancellationToken ct = default)
    {
        // The name is optional: the version below is named v{count+1} when the caller does not supply one. Throwing
        // here made a legitimate request a server fault, because the caller only ever sees a 500.
        WorkflowDefinitionGuard.EnsureValid(definition);

        var workflow = await database.Workflows
            .Include(row => row.Versions)
            .FirstOrDefaultAsync(row => row.Id == workflowId, ct);

        if (workflow is null) return null;

        var next = workflow.Versions.Count + 1;

        var version = new WorkflowVersion
        {
            Id = Guid.NewGuid(),
            WorkflowId = workflowId,
            Name = string.IsNullOrWhiteSpace(name) ? $"v{next}" : name.Trim(),
            Definition = definition,
            IsActive = false,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        database.WorkflowVersions.Add(version);
        await database.SaveChangesAsync(ct);
        return version;
    }

    /// <summary>
    /// Makes one version the default, clearing every sibling.
    ///
    /// The clear and the set happen in one save, so no reader can observe two defaults.
    /// </summary>
    public async Task<Workflow?> SetDefaultVersionAsync(
        Guid workflowId, Guid versionId, CancellationToken ct = default)
    {
        var workflow = await database.Workflows
            .Include(row => row.Versions)
            .FirstOrDefaultAsync(row => row.Id == workflowId, ct);

        if (workflow is null) return null;

        var target = workflow.Versions.FirstOrDefault(version => version.Id == versionId);
        if (target is null) return null;

        foreach (var version in workflow.Versions) version.IsActive = version.Id == versionId;

        await database.SaveChangesAsync(ct);
        return workflow;
    }

    /// <summary>Removes the default marker from every version, leaving the workflow with none.</summary>
    public async Task<Workflow?> ClearDefaultVersionAsync(Guid workflowId, CancellationToken ct = default)
    {
        var workflow = await database.Workflows
            .Include(row => row.Versions)
            .FirstOrDefaultAsync(row => row.Id == workflowId, ct);

        if (workflow is null) return null;

        foreach (var version in workflow.Versions) version.IsActive = false;

        await database.SaveChangesAsync(ct);
        return workflow;
    }
}
