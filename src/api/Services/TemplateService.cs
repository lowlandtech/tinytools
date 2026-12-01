using LowlandTech.TinyTools.Api.Domain;
using LowlandTech.TinyTools.Core.Abstractions;
using LowlandTech.TinyTools.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace LowlandTech.TinyTools.Api.Services;

/// <summary>The template library over the server's own database.</summary>
public sealed class TemplateService(TinyToolsDbContext database, ITemplateExecutor executor) : ITemplateLibrary
{
    public Task<List<Template>> ListAsync(CancellationToken ct = default) =>
        database.Templates
            .AsNoTracking()
            .Include(template => template.Versions)
            .Include(template => template.Packages)
            // Labels and their group are what the workspace renders as chips, so they are part of the
            // shape a reader sees rather than a lazy detail fetched later.
            .Include(template => template.Labels)
            .ThenInclude(label => label.Group)
            .OrderBy(template => template.Name)
            .ToListAsync(ct);

    public Task<Template?> GetAsync(Guid id, CancellationToken ct = default) =>
        database.Templates
            .Include(template => template.Versions)
            .Include(template => template.Packages).ThenInclude(package => package.Imports)
            .Include(template => template.Labels)
            .ThenInclude(label => label.Group)
            .FirstOrDefaultAsync(template => template.Id == id, ct);

    public async Task<Template> CreateAsync(Template template, CancellationToken ct = default)
    {
        // Two labels may share one group, and each arrives as its own deserialized instance. EF tracks new
        // entities by reference, not by key, so those two instances become two INSERTs and the second fails
        // on the primary key. Collapsing them to one instance first makes the graph say what the request
        // meant: a single group, referenced by every label that belongs to it.
        var groupsById = new Dictionary<Guid, TemplateLabelGroup>();

        foreach (var label in template.Labels)
        {
            if (label.Group is not { } group) continue;

            if (groupsById.TryGetValue(group.Id, out var existing))
            {
                // Point this label at the instance already seen, and drop the duplicate.
                label.Group = existing;
                continue;
            }

            groupsById[group.Id] = group;
        }

        // A group that already exists is an existing row, not a new one.
        foreach (var group in groupsById.Values)
        {
            var known = database.TemplateLabelGroups.Local.Any(local => local.Id == group.Id)
                || database.TemplateLabelGroups.Any(row => row.Id == group.Id);

            if (known) database.Entry(group).State = EntityState.Unchanged;
        }

        database.Templates.Add(template);
        await database.SaveChangesAsync(ct);
        return template;
    }

    public async Task<Template?> UpdateAsync(Template template, CancellationToken ct = default)
    {
        // Load the aggregate's existing label links. Marking a disconnected template Modified only
        // updates the template row; EF does not infer replacements for its many-to-many Labels
        // collection. That left a label picker looking successful while a reload restored the old set.
        var current = await database.Templates
            .Include(row => row.Versions)
            .Include(row => row.Packages).ThenInclude(package => package.Imports)
            .Include(row => row.Labels).ThenInclude(label => label.Group)
            .FirstOrDefaultAsync(row => row.Id == template.Id, ct);
        if (current is null) return null;

        current.Name = template.Name;
        current.IsActive = template.IsActive;
        var labelIds = template.Labels.Select(label => label.Id).ToHashSet();
        foreach (var removed in current.Labels.Where(label => !labelIds.Contains(label.Id)).ToArray())
            current.Labels.Remove(removed);

        var existingIds = current.Labels.Select(label => label.Id).ToHashSet();
        var labelsToAdd = labelIds.Except(existingIds).ToArray();
        if (labelsToAdd.Length > 0)
        {
            var labels = await database.TemplateLabels
                .Where(label => labelsToAdd.Contains(label.Id))
                .ToListAsync(ct);
            foreach (var label in labels) current.Labels.Add(label);
        }

        await database.SaveChangesAsync(ct);
        return current;
    }

    public async Task<TemplateVersion?> CreateVersionAsync(Guid templateId, TemplateVersionDraft draft, CancellationToken ct = default)
    {
        var template = await database.Templates.Include(row => row.Versions)
            .FirstOrDefaultAsync(row => row.Id == templateId, ct);
        if (template is null) return null;

        var version = new TemplateVersion
        {
            Id = Guid.NewGuid(),
            TemplateId = templateId,
            Name = $"v{template.Versions.Select(VersionNumber).DefaultIfEmpty(0).Max() + 1}",
            Content = draft.Content,
            Json = draft.Json,
            Text = draft.Text,
            DataType = draft.DataType,
            IsActive = false,
        };
        database.TemplateVersions.Add(version);
        await database.SaveChangesAsync(ct);
        return version;
    }

    public async Task<bool> SetVersionDefaultAsync(Guid templateId, Guid versionId, TemplateVersionDefaultChange change, CancellationToken ct = default)
    {
        var template = await database.Templates.Include(row => row.Versions)
            .FirstOrDefaultAsync(row => row.Id == templateId, ct);
        if (template is null || template.Versions.All(version => version.Id != versionId)) return false;

        foreach (var version in template.Versions)
            version.IsActive = change.IsDefault && version.Id == versionId;

        await database.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var template = await database.Templates.FindAsync([id], ct);
        if (template is null) return false;
        database.Templates.Remove(template);
        await database.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Renders arbitrary content against its data. The endpoint already calls the executor
    /// directly; this method exists so the library contract is complete and a client can render
    /// without a second code path.
    /// </summary>
    public Task<string> RenderAsync(string template, string json, CancellationToken ct = default) =>
        Task.FromResult(executor.Render(template, json));

    private static int VersionNumber(TemplateVersion version) =>
        version.Name.Length > 1
        && version.Name[0] is 'v' or 'V'
        && int.TryParse(version.Name.AsSpan(1), out var number)
            ? number
            : 0;

    public async Task<TemplateValidation?> ValidateVersionAsync(Guid versionId, CancellationToken ct = default)
    {
        var version = await database.TemplateVersions.FindAsync([versionId], ct);
        if (version is null) return null;
        if (version.Json is null || version.Text is null)
            throw new InvalidOperationException("The version carries no test JSON or expected text.");

        TemplateValidation validation;
        try
        {
            validation = executor.Validate(version.Content, version.Json, version.Text);
        }
        catch (System.Text.Json.JsonException exception)
        {
            // The version's stored data is not JSON. That is a defect in the stored template, so it
            // is refused with a named reason instead of surfacing as an unhandled 500.
            throw new InvalidOperationException(
                $"The version's data is not valid JSON: {exception.Message}", exception);
        }
        version.IsValid = validation.Valid;
        await database.SaveChangesAsync(ct);
        return validation;
    }
}
