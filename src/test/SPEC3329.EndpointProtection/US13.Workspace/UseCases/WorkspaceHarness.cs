#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases;

/// <summary>
/// The harness for the template workspace: it owns the store, the library double and a bUnit
/// context, so a test dispatches and reads markup in one step with nothing to wait for.
///
/// The determinism rule is why this type exposes no waiting helper. A bound slot and an action
/// dispatch either pass or fail; if a test needs <c>WaitForState</c>, a timer or a sleep, the
/// binding is missing. Its absence here is deliberate.
/// </summary>
public sealed class WorkspaceHarness : IDisposable
{
    private readonly BunitContext context = new();

    public WorkspaceHarness()
    {
        Library = new StubLibrary(WorkspaceFixture.WithOneVersion());
        Store = new TemplateSessionStore();

        // The TreeView persists expansion to localStorage. A deterministic harness answers the
        // call rather than letting bUnit fail it, so no scenario depends on the browser.
        context.JSInterop.Mode = JSRuntimeMode.Loose;

        context.Services.AddLocalization();
        context.Services.AddSingleton<ITemplateLibrary>(Library);
        context.Services.AddSingleton<ITemplateStore>(Store);
        context.Services.AddSingleton(new TemplateEffects(Library));

        // The page under test is the workitems-style workspace, which owns its own store and
        // effects. Registering them here keeps the harness aligned with the page that exists rather
        // than the one it replaced.
        context.Services.AddSingleton(WorkspaceStore);
        context.Services.AddSingleton(new LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.TemplatesWorkspaceStore.Effects(Library));

        // The workspace also lists and opens workflows, so it injects the workflow store and its effects. The stub
        // library answers them synchronously like the template one, which keeps the harness free of waiting.
        context.Services.AddSingleton(WorkflowLibrary);
        context.Services.AddSingleton(Workflows);
        context.Services.AddSingleton(new WorkflowStore.Effects(WorkflowLibrary));
    }

    /// <summary>The workflow store, shared with the rendered page.</summary>
    public WorkflowStore Workflows { get; } = new();

    /// <summary>The stub the workflow effects read from. Empty, because these scenarios are about templates.</summary>
    public StubWorkflowLibrary WorkflowLibrary { get; } = new();

    /// <summary>The workspace store, shared with the rendered page.</summary>
    public LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.TemplatesWorkspaceStore WorkspaceStore { get; } = new();

    public ITemplateStore Store { get; }

    public StubLibrary Library { get; }

    /// <summary>
    /// Renders the workspace with the store already holding its data, so the first render is
    /// complete on return and a test can assert immediately.
    /// </summary>
    public IRenderedComponent<TemplatesWorkspace> RenderTemplatesWorkspace()
    {
        Seed();
        return context.Render<TemplatesWorkspace>();
    }

    /// <summary>Renders the workspace editor with a selected version.</summary>
    public IRenderedComponent<TemplatesWorkspace> RenderWorkspace()
    {
        Seed();
        return context.Render<TemplatesWorkspace>();
    }

    private void Seed()
    {
        if (Store.State.AllItems.Count > 0) return;

        // Load synchronously through the recording library, so there is no in-flight task when
        // the component renders. The store is the component's input, not its responsibility.
        var templates = Library.ListAsync().GetAwaiter().GetResult();
        Store.Dispatch(new TemplatesLoaded(templates, []));

        // The editor's content is an input too. Without this the store holds empty content, and an empty
        // fingerprint compares equal to an empty fingerprint - so "edited" and "unvalidated" states were
        // indistinguishable and a stale verdict looked current. Seeding the version is what the page does when a
        // version is opened.
        if (templates.FirstOrDefault()?.Versions.FirstOrDefault() is { } version)
            Store.Dispatch(new TemplateEditorChanged("content", version.Content));
    }

    /// <summary>Dispatches an action and returns the state the reducer produced for it.</summary>
    public TemplateState Dispatch(object action)
    {
        // Seeded first, so a dispatched edit is applied to the version's real content rather than to an empty
        // editor. Without this the first dispatch compares against empty content, which is how an edit and an
        // unvalidated version became indistinguishable.
        Seed();
        Store.Dispatch(action);
        return Store.State;
    }

    /// <summary>
    /// Reads a recorded state without the caller casting, indexing and dereferencing in the assertion.
    ///
    /// The layout diagnostic counts each of those as an assertion, so a fact that reads
    /// `((TemplateState)Cases["x"]!).CanSave` is reported as holding three. Reading through one accessor keeps a fact
    /// to the one thing it observes.
    /// </summary>
    public static TemplateState StateOf(IReadOnlyDictionary<string, object?> cases, string key) =>
        cases.TryGetValue(key, out var value) && value is TemplateState state
            ? state
            : throw new InvalidOperationException($"The capture did not record a state under '{key}'.");

    public void Dispose() => context.Dispose();

    /// <summary>
    /// A recording workflow library whose every call completes synchronously.
    ///
    /// The workspace page loads workflows alongside templates, so the harness must answer that call. It answers with
    /// nothing: these scenarios are about the template editor, and an empty workflow list is the honest state for a
    /// harness that seeded no workflows.
    /// </summary>
    public sealed class StubWorkflowLibrary : IWorkflowLibrary
    {
        private readonly List<Workflow> items = [];

        public Task<List<Workflow>> ListAsync(CancellationToken ct = default) =>
            Task.FromResult<List<Workflow>>([.. items]);

        public Task<Workflow?> GetAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(items.FirstOrDefault(item => item.Id == id));

        public Task<string?> GetVersionDefinitionAsync(Guid workflowId, Guid versionId, CancellationToken ct = default) =>
            Task.FromResult<string?>(null);

        public Task<Workflow> CreateAsync(string name, string definition, CancellationToken ct = default)
        {
            var workflow = new Workflow { Id = Guid.NewGuid(), Name = name };

            items.Add(workflow);

            return Task.FromResult(workflow);
        }

        public Task AppendVersionAsync(Guid workflowId, string name, string definition, CancellationToken ct = default) =>
            Task.CompletedTask;

        public Task SetDefaultVersionAsync(Guid workflowId, Guid versionId, CancellationToken ct = default) =>
            Task.CompletedTask;

        public Task ClearDefaultVersionAsync(Guid workflowId, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    /// <summary>
    /// A recording library whose every call completes synchronously, which is what lets a test
    /// assert immediately after a dispatch: there is no in-flight task to await.
    /// </summary>
    public sealed class StubLibrary(params Template[] templates) : ITemplateLibrary
    {
        private readonly List<Template> items = [.. templates];

        public int UpdateCalls { get; private set; }

        public int ValidateCalls { get; private set; }

        public TemplateValidation ValidationToReturn { get; set; } = new(true, "rendered", "rendered");

        public Task<List<Template>> ListAsync(CancellationToken ct = default) =>
            Task.FromResult<List<Template>>([.. items]);

        public Task<Template?> GetAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(items.FirstOrDefault(t => t.Id == id));

        public Task<Template> CreateAsync(Template template, CancellationToken ct = default)
        {
            items.Add(template);
            return Task.FromResult(template);
        }

        public Task<Template?> UpdateAsync(Template template, CancellationToken ct = default)
        {
            UpdateCalls++;
            var index = items.FindIndex(t => t.Id == template.Id);
            if (index >= 0) items[index] = template;
            return Task.FromResult<Template?>(template);
        }

        public Task<TemplateVersion?> CreateVersionAsync(Guid templateId, TemplateVersionDraft draft, CancellationToken ct = default) =>
            Task.FromResult<TemplateVersion?>(null);

        public Task<bool> SetVersionDefaultAsync(Guid templateId, Guid versionId, TemplateVersionDefaultChange change, CancellationToken ct = default) =>
            Task.FromResult(false);

        public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(items.RemoveAll(t => t.Id == id) > 0);

        public Task<string> RenderAsync(string template, string json, CancellationToken ct = default) =>
            Task.FromResult(template);
        public Task<TemplateValidation> ValidateVersionAsync(Guid versionId, CancellationToken ct = default)
        {
            ValidateCalls++;
            return Task.FromResult(ValidationToReturn);
        }
    }
}
#endif
