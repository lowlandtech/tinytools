using LowlandTech.TinyTools.Workflows;

namespace LowlandTech.TinyTools.Frontend.Features.Workflows;

/// <summary>
/// The workflow editor's store and its server effects.
///
/// The store owns the state and raises <see cref="Changed"/> after every dispatch, which is the one notification path
/// a view subscribes to. It holds no copy a component could mutate: dispatching is the only way to change it.
/// </summary>
public sealed class WorkflowStore
{
    public WorkflowState State { get; private set; } = new();

    public event Action? Changed;

    public void Dispatch(object action)
    {
        ArgumentNullException.ThrowIfNull(action);
        State = WorkflowReducer.Reduce(State, action);
        Changed?.Invoke();
    }

    /// <summary>
    /// The server side of authoring.
    ///
    /// Kept on the store rather than in a page so a test can drive the same effects without a component, and so the
    /// page has no network code of its own.
    /// </summary>
    public sealed class Effects(IWorkflowLibrary library)
    {
        public async Task LoadAsync(WorkflowStore store, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);

            try
            {
                store.Dispatch(new WorkflowsLoaded(await library.ListAsync(ct)));
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                store.Dispatch(new WorkflowFailed(exception.Message));
            }
        }

        /// <summary>
        /// Opens a workflow's version for editing.
        ///
        /// The version id is chosen by the caller: the default one from the list, or an exact one the user picked.
        /// </summary>
        public async Task OpenAsync(
            WorkflowStore store, Workflow workflow, Guid versionId, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(workflow);

            try
            {
                var definition = await library.GetVersionDefinitionAsync(workflow.Id, versionId, ct)
                    ?? "{}";

                var document = JsonSerializer.Deserialize<WorkflowDefinitionDocument>(
                    definition, WorkflowDefinitionDocument.JsonOptions) ?? new();

                store.Dispatch(new WorkflowOpened(workflow, document, versionId));
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException or JsonException)
            {
                store.Dispatch(new WorkflowFailed(exception.Message));
            }
        }

        /// <summary>Creates a workflow with a single starter step, so the editor opens on something editable.</summary>
        public async Task CreateAsync(WorkflowStore store, string name, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            try
            {
                // A starter step must be valid, because the API refuses an invalid one and creation would fail
                // with a 400 the user cannot act on. The placeholder is clearly a placeholder, and the editor's
                // local refusal guides the user to replace it.
                var starter = new WorkflowStep
                {
                    Id = "step-1",
                    Type = "template",
                    Template = "Template.tpl",
                    Output = "output.txt",
                    When = "always",
                    Item = "item",
                };

                var document = new WorkflowDefinitionDocument
                {
                    Name = name.Trim(),
                    Steps = [starter],
                };

                var workflow = await library.CreateAsync(
                    name.Trim(), JsonSerializer.Serialize(document, WorkflowDefinitionDocument.JsonOptions), ct);

                store.Dispatch(new WorkflowsLoaded([.. store.State.Workflows, workflow]));

                var versionId = workflow.Versions.FirstOrDefault()?.Id;

                if (versionId is { } id) await OpenAsync(store, workflow, id, ct);
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                store.Dispatch(new WorkflowFailed(exception.Message));
            }
        }

        /// <summary>Makes one version the workflow's default, which is what a CLI run resolves.</summary>
        public async Task SetDefaultVersionAsync(
            WorkflowStore store, Workflow workflow, Guid versionId, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(workflow);

            try
            {
                await library.SetDefaultVersionAsync(workflow.Id, versionId, ct);
                await LoadAsync(store, ct);
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                store.Dispatch(new WorkflowFailed(exception.Message));
            }
        }

        /// <summary>Removes the default marker, leaving the workflow with no current version.</summary>
        public async Task ClearDefaultVersionAsync(
            WorkflowStore store, Workflow workflow, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);
            ArgumentNullException.ThrowIfNull(workflow);

            try
            {
                await library.ClearDefaultVersionAsync(workflow.Id, ct);
                await LoadAsync(store, ct);
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                store.Dispatch(new WorkflowFailed(exception.Message));
            }
        }

        /// <summary>
        /// Saves the open document as a new version.
        ///
        /// It appends rather than updating, because that is what makes a published version reproducible: the CLI can
        /// name a version and be sure it will still be that definition tomorrow.
        /// </summary>
        public async Task SaveAsync(WorkflowStore store, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(store);

            if (store.State.Selected is not { } workflow) return;
            if (store.State.SaveRefusal is { } refusal)
            {
                store.Dispatch(new WorkflowFailed(refusal));
                return;
            }

            store.Dispatch(new WorkflowSaveStarted());

            try
            {
                // A class, not a record: the document is assembled from what the editor holds now.
                var document = new WorkflowDefinitionDocument
                {
                    Name = store.State.Name,
                    Variables = store.State.Document?.Variables ?? new(StringComparer.Ordinal),
                    Steps = [.. store.State.Steps],
                    TemplateVersionPins = store.State.Document?.TemplateVersionPins ?? new(StringComparer.Ordinal),
                };

                await library.AppendVersionAsync(
                    workflow.Id, string.Empty, JsonSerializer.Serialize(document, WorkflowDefinitionDocument.JsonOptions), ct);

                store.Dispatch(new WorkflowSaved());
                await LoadAsync(store, ct);
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                store.Dispatch(new WorkflowFailed(exception.Message));
            }
        }
    }
}
