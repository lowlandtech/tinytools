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
        // Two labels may share one group. Adding the template cascades its labels, and each label
        // carries the same group instance, so EF would try to insert that group once per label and
        // fail on the second with a primary-key violation. Marking the shared groups unchanged makes
        // the graph say what the request meant: these groups already exist.
        var sharedGroups = template.Labels
            .Where(label => label.Group is not null)
            .Select(label => label.Group!)
            .GroupBy(group => group.Id)
            .Select(group => group.First())
            .ToList();

        foreach (var group in sharedGroups)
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
        // A modified row that does not exist makes EF throw a concurrency exception, which the
        // endpoint cannot turn into a 404. A missing template is a lookup answer, not a failure.
        var exists = await database.Templates.AsNoTracking().AnyAsync(row => row.Id == template.Id, ct);
        if (!exists) return null;

        database.Entry(template).State = EntityState.Modified;
        await database.SaveChangesAsync(ct);
        return template;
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
