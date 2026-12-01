
namespace LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

/// <summary>
/// The store of the workitems-style workspace.
///
/// The store owns the state and raises <see cref="Changed"/> after every dispatch, which is the one
/// notification path the page subscribes to. It deliberately holds no copy of the state in a field a
/// component could mutate: the only way to change it is to dispatch.
/// </summary>
public sealed class TemplatesWorkspaceStore
{
    public TemplatesWorkspaceState State { get; private set; } = new();

    /// <summary>Raised after an action changed the state, so a view can re-render.</summary>
    public event Action? Changed;

    public void Dispatch(object action)
    {
        ArgumentNullException.ThrowIfNull(action);
        State = TemplatesWorkspaceReducer.Reduce(State, action);
        Changed?.Invoke();
    }

    /// <summary>
    /// The side of the workspace that talks to the server.
    ///
    /// Kept on the store rather than in the page so a test can drive the same effects without a
    /// component, and so the page has no network code of its own.
    /// </summary>
    public sealed class Effects(ITemplateLibrary library)
    {
        public async Task LoadAsync(TemplatesWorkspaceStore store, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);

            try
            {
                var templates = await library.ListAsync(ct);
                var labels = templates
                    .SelectMany(template => template.Labels)
                    .GroupBy(label => label.Id)
                    .Select(group => group.First())
                    .ToList();

                store.Dispatch(new WorkspaceLoaded(templates, labels));
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                store.Dispatch(new WorkspaceFailed(exception.Message));
            }
        }

        /// <summary>
        /// Creates a template with one empty version and reloads.
        ///
        /// The server is the authority: the workspace reloads after the call, so the list shows what
        /// the library holds rather than what the page hoped it created.
        /// </summary>
        public async Task CreateAsync(
            TemplatesWorkspaceStore store, string name, string content, string json, string text,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            var template = new Template { Id = Guid.NewGuid(), Name = name.Trim(), IsActive = true };
            template.Versions.Add(new TemplateVersion
            {
                Id = Guid.NewGuid(),
                TemplateId = template.Id,
                Name = "v1",
                Content = content,
                Json = string.IsNullOrWhiteSpace(json) ? "{}" : json,
                Text = text,
                IsActive = true,
            });

            await library.CreateAsync(template, ct);
            await LoadAsync(store, ct);
        }

        /// <summary>Attaches a label to the selected template and persists the template.</summary>
        public async Task AddLabelAsync(
            TemplatesWorkspaceStore store, TemplateLabel label, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(label);

            store.Dispatch(new WorkspaceLabelAdded(label));

            if (store.State.Selected is { } template)
                await library.UpdateAsync(template, ct);
        }

        /// <summary>
        /// Replaces the selected template's labels and persists the template.
        ///
        /// One call rather than add/remove pairs, because the exclusivity rule can do both at once: picking
        /// a second label from an exclusive group removes the first and adds the new one in a single change.
        /// </summary>
        public async Task SetLabelsAsync(
            TemplatesWorkspaceStore store, Template template, IReadOnlyList<TemplateLabel> labels,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(template);
            ArgumentNullException.ThrowIfNull(labels);

            if (store.State.Selected is { } current)
            {
                var updated = new Template
                {
                    Id = current.Id,
                    Name = current.Name,
                    IsActive = current.IsActive,
                    Versions = current.Versions,
                    Packages = current.Packages,
                    Labels = [.. labels],
                };

                var saved = await library.UpdateAsync(updated, ct);
                if (saved is null)
                    throw new InvalidOperationException("The selected template no longer exists.");
            }

            // Reflect the selection only after the server accepts it. This keeps the drawer aligned with
            // the persisted association and lets a failed write leave the current state intact.
            store.Dispatch(new WorkspaceTemplateLabelsChanged(labels));
        }

        /// <summary>Detaches a label from the selected template and persists the template.</summary>
        public async Task RemoveLabelAsync(
            TemplatesWorkspaceStore store, Guid labelId, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);

            store.Dispatch(new WorkspaceLabelRemoved(labelId));

            if (store.State.Selected is { } template)
                await library.UpdateAsync(template, ct);
        }
    }
}
