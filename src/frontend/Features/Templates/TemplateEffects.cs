using LowlandTech.TinyTools.Core.Abstractions;
using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Frontend.Features.Templates;

/// <summary>
/// The store the effects write to. The page supplies it, so the effects hold no
/// dependency on a particular store implementation.
/// </summary>
public interface ITemplateStore
{
    TemplateState State { get; }

    void Dispatch(object action);

    /// <summary>Raised after a dispatch changed the state, so a view can re-render.</summary>
    event Action? Changed;
}

/// <summary>
/// The side of the templates feature that talks to the server: it reads through
/// <see cref="ITemplateLibrary"/> and dispatches the messages the reducer already
/// handles.
///
/// Foundry's effects additionally synchronised a graph store and persisted open
/// tabs. Neither surface exists in this repository yet, so they are not ported
/// here; a thin adapter can add them without changing these handlers.
/// </summary>
public sealed class TemplateEffects(ITemplateLibrary library)
{
    public async Task<TemplateVersion> CreateVersionAsync(Guid templateId, TemplateVersionDraft draft, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        return await library.CreateVersionAsync(templateId, draft, ct)
               ?? throw new InvalidOperationException("The template no longer exists.");
    }

    public async Task SetVersionDefaultAsync(Guid templateId, Guid versionId, bool isDefault, CancellationToken ct = default)
    {
        var changed = await library.SetVersionDefaultAsync(templateId, versionId, new TemplateVersionDefaultChange(isDefault), ct);
        if (!changed) throw new InvalidOperationException("The template version no longer exists.");
    }

    /// <summary>Loads the library and caches every version with its template.</summary>
    public async Task LoadAsync(ITemplateStore store, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var templates = await library.ListAsync(ct);
        LoadCached(store, templates);
    }

    /// <summary>Seeds the version store from the workspace's already loaded template records.</summary>
    public void LoadCached(ITemplateStore store, IReadOnlyList<Template> templates)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(templates);

        var snapshot = templates.ToList();
        var cache = new Dictionary<Guid, TemplateVersion?>();
        foreach (var template in snapshot)
        {
            foreach (var version in template.Versions)
                cache[version.Id] = version;
        }

        store.Dispatch(new TemplatesLoaded(snapshot, cache));
    }

    /// <summary>
    /// Selects a template node: loads its versions in the reducer's order and
    /// dispatches both the selection and the loaded versions.
    /// </summary>
    public async Task SelectNodeAsync(ITemplateStore store, TemplateSelectNode action, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(action);

        // The action carries whichever node was clicked. When that node is a version, its EntityId
        // is the version's id, and asking the library for a template with it returns null - so no
        // versions load and the editor stays empty. That is why selecting a version did nothing.
        // Resolve the owning template first, from the store the page already holds.
        var templateId = action.NodeType == "version"
            ? store.State.FindVersion(action.EntityId)?.TemplateId ?? action.EntityId
            : action.EntityId;

        var template = store.State.FindTemplate(templateId);
        if (template is null)
        {
            template = await library.GetAsync(templateId, ct);
            if (template is not null)
                LoadCached(store, [.. store.State.AllItems, template]);
        }

        var versions = template?.Versions
            .OrderByDescending(version => version.Name, StringComparer.Ordinal)
            .ToList() ?? [];

        store.Dispatch(action);
        store.Dispatch(new TemplateVersionsLoaded(action.EntityId, versions));
    }


    /// <summary>
    /// Validates one version and reports the outcome, including the server's own
    /// refusal text, so the page can show why a version did not validate.
    /// </summary>
    public async Task ValidateVersionAsync(ITemplateStore store, Guid versionId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        store.Dispatch(new TemplateValidateStarted());

        try
        {
            var validation = await library.ValidateVersionAsync(versionId, ct);
            if (validation is null)
                store.Dispatch(new TemplateValidateCompleted(null, "The version no longer exists."));
            else
                store.Dispatch(new TemplateValidateCompleted(validation, null));
        }
        catch (InvalidOperationException exception)
        {
            store.Dispatch(new TemplateValidateCompleted(null, exception.Message));
        }
    }

    /// <summary>
    /// Creates a template with one empty version and reloads.
    ///
    /// The server is the authority: the page reloads after the call, so what the grid shows is
    /// what the library now holds rather than what the page hoped it created. A template with no
    /// version would be unopenable in the workspace, so the first version is created here.
    /// </summary>
    public async Task CreateTemplateAsync(ITemplateStore store, CreateTemplateModel model, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(model.Name);

        var template = new Template
        {
            Id = Guid.NewGuid(),
            Name = model.Name.Trim(),
            IsActive = true,
        };

        template.Versions.Add(new TemplateVersion
        {
            Id = Guid.NewGuid(),
            TemplateId = template.Id,
            Name = "v1",
            // The template is created whole. Empty content here was the defect: a template that
            // looks complete in the list and renders nothing.
            Content = model.Content,
            Json = string.IsNullOrWhiteSpace(model.Json) ? "{}" : model.Json,
            Text = model.Text,
            IsActive = true,
        });

        await library.CreateAsync(template, ct);
        store.Dispatch(new TemplateSetCreating(false));
        await LoadAsync(store, ct);
    }

    /// <summary>
    /// Renders the editor's content against its data and reports the engine's answer.
    ///
    /// The engine runs on the server, so this never parses the template locally: a refusal arrives
    /// as the engine's own message and is surfaced rather than swallowed.
    /// </summary>
    public async Task RenderAsync(ITemplateStore store, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        store.Dispatch(new TemplateRenderStarted());

        try
        {
            var output = await library.RenderAsync(store.State.VersionContent, store.State.VersionJson, ct);
            store.Dispatch(new TemplateRenderCompleted(output, null));
        }
        catch (InvalidOperationException exception)
        {
            store.Dispatch(new TemplateRenderCompleted(null, exception.Message));
        }
    }

    /// <summary>Deletes a template and reloads the library so the list cannot go stale.</summary>
    public async Task DeleteAsync(ITemplateStore store, Guid templateId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        if (!await library.DeleteAsync(templateId, ct))
        {
            // A template that is already gone is not an error; the list is still reloaded.
        }

        store.Dispatch(new TemplateDeleteCompleted(templateId.ToString()));
        await LoadAsync(store, ct);
    }

    /// <summary>
    /// Saves the editor's content back to its version.
    ///
    /// Refuses when the store says the current bytes were not accepted by the engine: that
    /// predicate is the same one the Save control binds to, so a direct call cannot store a
    /// stale or unvalidated template. The guard lives here rather than only in the view because
    /// the view is not the only caller - a key handler or a test harness dispatches too.
    /// </summary>
    public async Task SaveVersionAsync(ITemplateStore store, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        if (!store.State.CanSave)
            throw new InvalidOperationException(
                "The version cannot be saved until the engine has accepted the content currently in the editor.");

        var current = store.State.CurrentVersion
            ?? throw new InvalidOperationException("Select a version before saving.");

        var template = store.State.FindTemplate(current.TemplateId)
            ?? throw new InvalidOperationException("The version's template is not loaded.");

        current.Content = store.State.VersionContent;
        current.Json = store.State.VersionJson;
        current.Text = store.State.VersionText;

        await library.UpdateAsync(template, ct);
        store.Dispatch(new TemplateSaveCompleted());
        await LoadAsync(store, ct);
    }
}
